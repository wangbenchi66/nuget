# Easy.Serilog.Core 改进建议

> 基于 `SerilogHostSetup.cs`、`SerilogOptions.cs`、`EasyLogger.cs`、`Easy.Serilog.Core.csproj` 的完整代码审查。

---

## 一、代码层面问题

### 1.1 【Bug】方式三文件路径重复拼接

`ConfigureFile(FileOptions)` 中 `AppDomain.CurrentDomain.BaseDirectory` 被拼接了两次：

```csharp
// 第一次拼接
var basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, options.Path);
// 第二次拼接（basePath 已经包含 BaseDirectory）
var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, basePath, $"{logLevel}.txt");
```

实际生成路径会变成 `C:\app\C:\app\Serilog\Information.txt`（Windows 上因为绝对路径会被 Path.Combine 截断所以不报错，但在 Linux 上会产生错误的嵌套路径）。

**修复**：去掉第二次 `Path.Combine` 中的 `AppDomain.CurrentDomain.BaseDirectory`。

---

### 1.2 【Bug】`consoleMinimumLevel` 参数语义混乱

方式一中 `consoleMinimumLevel` 参数同时承担两个职责：

```csharp
// 当为 null 时：关闭控制台输出 + 全局最小级别默认 Information
// 当有值时：开启控制台输出 + 全局最小级别使用该值
var globalMinimumLevel = consoleMinimumLevel ?? LogEventLevel.Information;
```

这意味着无法实现"开启控制台输出但全局最小级别保持 Information"或"关闭控制台但全局最小级别设为 Debug"这样的常见组合。

**建议**：拆分为独立参数 `minimumLevel` 和 `consoleMinimumLevel`，或者改为 `enableConsole` 布尔值 + 独立的级别控制。

---

### 1.3 【性能】Regex 每次调用都重新创建

`GetProjectNameToLower()` 和 `AddEnrich()` 中每次调用都 `new Regex(...)`：

```csharp
var regex = new System.Text.RegularExpressions.Regex("[^a-zA-Z0-9]");
```

**建议**：提取为 `private static readonly Regex`，或使用 .NET 7+ 的 `[GeneratedRegex]` 源生成器。

---

### 1.4 【Bug】方式一和方式三行为不一致

| 行为 | 方式一 | 方式三 |
|------|--------|--------|
| 异步写入 | `WriteTo.Async(a => a.File(...))` | `WriteTo.File(...)` 同步 |
| 文件扩展名 | `.log` | `.txt` |
| 文件保留策略 | `retainedFileCountLimit: 10` | 无限制（依赖 `fileSizeLimitBytes`） |
| 文件大小限制 | 无 | `10 * 1024 * 1024`（10MB） |
| 编码 | `UTF8` | 默认（UTF8 带 BOM） |
| 健康检查过滤 | 无 | 有 `HealthCheckFilter` |
| 输出模板 | 支持自定义 | 注释掉了（使用 Serilog 默认模板） |

同一个库的两种配置方式产出日志格式完全不同，容易让使用者困惑。

**建议**：统一核心行为（异步、扩展名、保留策略、编码、模板），差异只体现在配置来源上。

---

### 1.5 【线程安全】`DefaultIgnoredSources` 可变静态数组

`AddDefaultIgnoredSources` 直接修改静态数组，无锁保护：

```csharp
DefaultIgnoredSources = DefaultIgnoredSources.Concat(sources).ToArray();
```

虽然实际场景中不太可能并发调用，但作为公共 NuGet 包应该保持防御性。

**建议**：使用 `ImmutableArray<string>` 或 `Interlocked.Exchange` 做原子替换。

---

### 1.6 【类型安全】配置选项类使用字符串表示枚举

`SerilogOptions.MinimumLevel` 和 `ConsoleOptions.Minlevel` 都是 `string` 类型，运行时通过 `Enum.Parse<LogEventLevel>` 转换，拼写错误只能在运行时发现。

**建议**：改为 `LogEventLevel` 枚举类型。JSON 反序列化支持枚举名称字符串到枚举值的自动转换。

---

### 1.7 【命名规范】`ConsoleOptions.Minlevel` 大小写不规范

C# 属性命名应为 PascalCase：`MinLevel` 或 `MinimumLevel`。当前 `Minlevel` 中 `l` 小写不符合规范。

**注意**：修改会导致 JSON 配置中的 key 名称变化（破坏性变更），需要同步更新文档和使用方的 appsettings.json。

---

### 1.8 【资源泄漏】`EasyLogger.Create` 每次创建新 Logger 实例

每次调用 `Create` 都会创建一个新的 Logger，内含 6 个文件写入管道。如果在 Transient/Scoped 生命周期的服务构造函数中调用，会创建大量 Logger 实例和文件句柄。

```csharp
// 每次 new SerilogApis 都会创建新的 Logger
public SerilogApis(ILogger<SerilogApis> logger)
{
    _fileLogger = EasyLogger.Create("FileLoggerTest"); // 每次都是新实例
}
```

**建议**：按 `filePrefix` 缓存 Logger 实例，相同前缀复用同一个 Logger。

```csharp
private static readonly ConcurrentDictionary<string, Serilog.ILogger> _cache = new();

public static Serilog.ILogger Create(string filePrefix)
{
    return _cache.GetOrAdd(filePrefix, prefix => CreateInternal(prefix));
}
```

---

### 1.9 【资源泄漏】`EasyLogger.Create<T>` 未释放 `SerilogLoggerFactory`

`SerilogLoggerFactory` 实现了 `IDisposable`，但当前代码创建后未释放。结合 1.8 的缓存改造，可以同时解决此问题。

---

### 1.10 【死代码】未使用的方法和注释掉的代码

| 代码 | 说明 |
|------|------|
| `AddEnrich()` 方法 | 私有方法，从未被调用 |
| `FailureCallback()` 方法 | 仅被注释掉的 Elasticsearch 代码引用 |
| `PingAndFilterUrisAsync()` 方法 | 同上 |
| 被注释的 Elasticsearch 配置块 | 大段注释代码 |
| 被注释的 `RollingFile` 配置 | 多处 |
| 被注释的输出模板（带 `┌├└`） | 方式一中 |

这些死代码增加了阅读负担。如果 Elasticsearch 功能确实需要保留，建议移到独立分支或用 `#if` 预编译指令。

---

### 1.11 【文件头注释】旧命名空间残留

文件头部注释仍引用旧命名空间：

- `SerilogHostSetup.cs`：`命名空间：NetCore.Core`
- `SerilogOptions.cs`：`命名空间：NetCore.Core.Setups`

实际命名空间已迁移到 `Easy.Serilog.Core`。

---

### 1.12 【缺失】方式一未启用 `Enrich.FromLogContext()`

方式一中 `Enrich.FromLogContext()` 被注释掉了。没有它，通过 `LogContext.PushProperty()` 或 Serilog 的 `ForContext()` 添加的结构化属性不会出现在日志中，影响日志的上下文追踪能力。

**建议**：默认启用 `Enrich.FromLogContext()`，这是 Serilog 最基础的 Enricher。

---

## 二、使用层面问题

### 2.1 三种配置方式缺乏选型指引

方式一、二、三各有适用场景，但文档没有说明何时该用哪种。新用户容易选错或纠结。

**建议**：在 README 中添加选型表格：

| 场景 | 推荐方式 |
|------|----------|
| 快速上手，零配置 | 方式一 |
| 需要完全控制 Serilog 配置 | 方式二 |
| 需要自定义配置类、支持热更新 | 方式三 |

---

### 2.2 默认路径 `/home/logger/` 仅适用于 Linux

`DefaultFilePath` 固定返回 `/home/logger/{项目名}`，在 Windows 上会生成 `C:\home\logger\...` 这样的路径，虽然能运行但不符合 Windows 惯例。

**建议**：根据操作系统选择默认路径：
- Linux/macOS：`/var/log/{项目名}/` 或 `/home/logger/{项目名}/`
- Windows：`{AppDomain.BaseDirectory}/logs/`

或者更简单地统一使用相对路径 `logs/`，让日志跟着应用走。

---

### 2.3 `FileOptions` 配置项过少

方式三的 `FileOptions` 只有 `Path` 和 `RollingInterval` 两个属性，以下常用配置全部硬编码：

| 配置 | 当前值 | 是否可配 |
|------|--------|----------|
| 保留文件数 | 无限制 | 否 |
| 文件大小限制 | 10MB | 否 |
| 超大小滚动 | 是 | 否 |
| 输出模板 | Serilog 默认 | 否 |
| 编码 | 默认 | 否 |
| 异步写入 | 否 | 否 |

**建议**：补充常用属性并提供合理默认值。

---

### 2.4 `EasyLogger` 不支持方式二和方式三

`EasyLogger.Create` 仅在方式一的 `AddSerilogHost` 初始化后可用。如果使用方式二（JSON 配置）或方式三（配置类），`IsInitialized` 永远为 `false`。

**建议**：在方式三中也存储全局配置，或提供 `EasyLogger.Configure(...)` 手动初始化方法。

---

### 2.5 缺少结构化日志（JSON 格式）支持

现代日志聚合系统（ELK、Seq、Loki 等）通常需要 JSON 格式日志。当前三种方式都只支持文本模板格式。

**建议**：方式一添加 `useJsonFormat` 参数，方式三在 `FileOptions` 中添加 `Formatter` 配置项，底层使用 `Serilog.Formatting.Compact.CompactJsonFormatter`。

---

### 2.6 `UseSerilogSetup` 的请求日志模板硬编码中文

```csharp
p.MessageTemplate = "HTTP {RequestMethod} {RequestPath} 状态码 {StatusCode} 耗时 {Elapsed:0.0000} ms";
```

"状态码"和"耗时"是中文硬编码，如果有英文团队或国际化场景会不合适。

**建议**：提供可选参数覆盖模板，或使用不含自然语言的纯结构化格式。

---

### 2.7 缺少对 .NET 8+ `WebApplicationBuilder` 的直接支持

.NET 6+ 推荐使用 `WebApplicationBuilder` 而非 `IHostBuilder`。当前方式一和方式二都需要通过 `builder.Host` 中转：

```csharp
builder.Host.AddSerilogHost(); // 需要多一层 .Host
```

**建议**：添加 `WebApplicationBuilder` 的扩展方法，让调用更自然：

```csharp
builder.AddSerilogHost(); // 直接在 builder 上调用
```

---

### 2.8 缺少日志采样和限流能力

高并发场景下，大量 Debug/Verbose 日志会导致磁盘 IO 瓶颈。当前没有采样或限流机制。

**建议**：方式一添加可选的日志采样参数，或在文档中说明如何配合 `Serilog.Expressions` 实现条件过滤。

---

### 2.9 `HealthCheckFilter` 的过滤逻辑过于宽泛

```csharp
logEvent.Properties["RequestPath"].ToString().Contains("health")
```

任何路径包含 "health" 的请求都会被过滤，比如 `/api/health-records`（健康档案）也会被误伤。

**建议**：精确匹配 `/health` 或 `/healthz`，或改为可配置的路径列表。

---

### 2.10 缺少启动时日志确认输出

调用 `AddSerilogHost` 后没有任何确认信息。使用者不知道日志是否正确配置、文件写到了哪里。

**建议**：初始化完成后输出一条确认日志：

```
[Serilog] 日志初始化完成，文件路径: /home/logger/webapitest/，级别: Information
```

---

## 三、改进优先级建议

| 优先级 | 编号 | 改进项 | 原因 |
|--------|------|--------|------|
| 🔴 高 | 1.1 | 方式三路径重复拼接 Bug | 线上 Bug |
| 🔴 高 | 1.8 | EasyLogger 缓存 Logger 实例 | 资源泄漏 |
| 🟡 中 | 1.2 | 拆分 consoleMinimumLevel 参数 | API 语义错误 |
| 🟡 中 | 1.4 | 统一方式一和方式三行为 | 使用体验一致性 |
| 🟡 中 | 1.12 | 启用 Enrich.FromLogContext() | 结构化日志基础能力 |
| 🟡 中 | 2.4 | EasyLogger 支持方式二和方式三 | 功能完整性 |
| 🟡 中 | 2.7 | 支持 WebApplicationBuilder | 跟进 .NET 新 API |
| 🟢 低 | 1.3 | Regex 静态化 | 性能优化 |
| 🟢 低 | 1.5 | 线程安全 | 防御性编程 |
| 🟢 低 | 1.6 | 配置选项改用枚举 | 类型安全 |
| 🟢 低 | 2.1 | 添加选型指引 | 文档完善 |
| 🟢 低 | 2.2 | 跨平台默认路径 | 使用体验 |
| 🟢 低 | 2.10 | 启动确认日志 | 可观测性 |
