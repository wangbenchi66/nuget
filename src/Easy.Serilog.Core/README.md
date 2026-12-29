# Easy.Serilog.Core 使用说明

基于 Serilog 的日志封装，支持一行默认配置、委托配置、JSON 配置、按级别分文件写入、控制台输出，以及按前缀创建独立日志记录器 `EasyLogger`。

## 安装

```xml
<PackageReference Include="Easy.Serilog.Core" Version="2026.9.2" />
```

## 快速开始（一行配置）

```csharp
var builder = WebApplication.CreateBuilder(args);

// 一行完成初始化，使用全部默认配置
builder.Host.AddSerilogHost();

var app = builder.Build();
app.UseSerilogSetup();
```

默认行为：

- 按日志级别分别写入 `/home/logger/{小写项目名}/{级别名}.log`
- 异步写入、按天滚动、保留最近 10 个文件、单文件最大 10MB
- 不输出到控制台（需要时设置 `ConsoleMinimumLevel`）
- 内置框架日志源统一降为 `Warning` 级别
- 全局最小级别为 `Information`

## 方式一：代码配置

### 1. 选项委托（推荐）

后续新增选项不需要修改方法签名，直接通过 `SerilogSetupOptions` 设置：

```csharp
builder.Host.AddSerilogHost(options =>
{
    options.FilePath = "logs";                              // 日志目录，默认 /home/logger/{项目名}/
    options.MinimumLevel = LogEventLevel.Information;       // 全局最小级别
    options.ConsoleMinimumLevel = LogEventLevel.Information; // 控制台最小级别，null 不输出控制台
    options.IgnoredSources = new[] { "Microsoft" };          // 直接赋值会替换默认忽略源
    options.OutputTemplate = SerilogDefaults.DefaultOutputTemplate;
    options.EnableFileLogging = true;                        // 是否启用按级别分文件写入
    options.EnableLogContextEnrich = true;                   // 是否启用 Enrich.FromLogContext()

    // 文件滚动配置
    options.RollingInterval = RollingInterval.Day;
    options.RetainedFileCountLimit = 30;
    options.FileSizeLimitBytes = 50 * 1024 * 1024;

    // 按命名空间覆盖日志级别（优先级高于 IgnoredSources）
    options.LevelOverrides = new Dictionary<string, LogEventLevel>
    {
        ["Microsoft"] = LogEventLevel.Warning,
        ["System.Net.Http"] = LogEventLevel.Error
    };

    // 过滤健康检查请求日志（仅作用于文件输出），路径前缀支持自定义
    options.FilterHealthCheck = true;
    options.HealthCheckPrefixes = new[] { "/health", "/healthz", "/ready" };

    // 额外配置回调：在默认配置之后执行，可追加富化器、Sink 或修改配置
    options.ConfigureLogger = lc => lc.Enrich.WithProperty("Service", "demo");
});
```

`SerilogSetupOptions` 属性一览：

| 属性 | 默认值 | 说明 |
|------|--------|------|
| `FilePath` | null | 日志目录，null 使用默认路径 `/home/logger/{小写项目名}/` |
| `MinimumLevel` | `Information` | 全局最小日志级别 |
| `ConsoleMinimumLevel` | null | 控制台最小级别，null 表示不输出到控制台 |
| `IgnoredSources` | null | 忽略的日志源命名空间，null 时使用内置默认列表，统一覆盖为 `Warning`；直接赋值会替换默认列表 |
| `OutputTemplate` | null | 输出模板，null 时使用内置默认模板 |
| `EnableFileLogging` | true | 是否启用内置按级别分文件写入 |
| `EnableLogContextEnrich` | true | 是否启用 `Enrich.FromLogContext()` |
| `RollingInterval` | `Day` | 日志文件滚动间隔 |
| `RetainedFileCountLimit` | null | 保留的文件数量，null 时默认 10 |
| `FileSizeLimitBytes` | null | 单文件大小限制，null 时默认 10MB |
| `LevelOverrides` | null | 命名空间到日志级别的覆盖字典，直接赋值会替换已有项 |
| `FilterHealthCheck` | false | 是否过滤健康检查请求日志，仅作用于文件输出 |
| `HealthCheckPrefixes` | null | 健康检查路径前缀，null 时默认 `/health`、`/healthz`；范围匹配：`/health` 和 `/health/xxx` 命中，`/healthcheck-report` 不命中 |
| `ConfigureLogger` | null | 默认配置构建完成后的回调，仅作用于主日志，不会应用到 `EasyLogger` |

### 2. 清空默认配置后重新设置

`ClearDefaults()` 会清空内置的全部默认配置以及此前设置的选项，包括文件写入、控制台、忽略源、级别覆盖、输出模板、健康检查过滤、日志上下文富化、追加列表和 `ConfigureLogger` 回调。

```csharp
builder.Host.AddSerilogHost(options =>
{
    options.ClearDefaults();

    // 在清空之后设置新的值
    options.MinimumLevel = LogEventLevel.Information;
    options.ConfigureLogger = lc => lc.WriteTo.Console();
});
```

### 3. 在默认配置上叠加

直接给属性赋值是**替换**默认值；需要叠加时使用以下方法：

```csharp
builder.Host.AddSerilogHost(options =>
{
    // 在默认忽略源基础上追加
    options.AppendIgnoredSources("System.Net.Http", "System.Net.Sockets");

    // 添加或覆盖单个命名空间的日志级别
    options.AddLevelOverride("Microsoft", LogEventLevel.Error);

    // 批量叠加级别覆盖
    options.AppendLevelOverrides(new Dictionary<string, LogEventLevel>
    {
        ["System"] = LogEventLevel.Warning
    });

    // 开启健康检查过滤，并在默认 /health、/healthz 基础上追加前缀
    options.FilterHealthCheck = true;
    options.AppendHealthCheckPrefixes("/ready", "/live");
});
```

### 4. Serilog 原生委托

完全自定义 `LoggerConfiguration`，不走内置默认配置。注意：该方式不会初始化 `EasyLogger` 所需的配置快照，需要使用 `EasyLogger` 时请用选项委托方式。

```csharp
builder.Host.AddSerilogHost((ctx, lc) =>
{
    lc.MinimumLevel.Information()
      .WriteTo.Console()
      .WriteTo.File("logs/log.txt");
});
```

### 5. 旧版可选参数方式（保留）

```csharp
// 参数依次为：日志目录、全局级别、控制台级别、忽略源、输出模板
builder.Host.AddSerilogHost(filePath, minimumLevel, consoleMinimumLevel, ignoredSources, outputTemplate);
```

### 6. 追加默认忽略源

`SerilogDefaults.AddDefaultIgnoredSources` 用于在不修改库代码的情况下追加默认忽略源，需在 `AddSerilogHost` 之前调用：

```csharp
SerilogDefaults.AddDefaultIgnoredSources("System.Net.Http", "System.Net.Sockets");
```

## 方式二：官方 JSON 配置

完全使用 Serilog 官方 `appsettings.json` 配置格式（`Serilog.Settings.Configuration`）：

```csharp
builder.Host.AddSerilogHostJson(configuration);
```

该方式由 Serilog 自己读取配置，不具备 `EasyLogger` 所需的配置快照，如需使用 `EasyLogger` 请选择代码配置或自定义配置类方式。

## 方式三：自定义配置类

从 `appsettings.json` 的 `"Serilog"` 节绑定到 `SerilogOptions`：

```json
{
  "Serilog": {
    "MinimumLevel": "Information",
    "Override": {
      "Microsoft": "Warning",
      "System": "Warning"
    },
    "File": {
      "Path": "logs",
      "RollingInterval": "Day",
      "RetainedFileCountLimit": 10,
      "FileSizeLimitBytes": 10485760
    },
    "Console": {
      "Enabled": true,
      "MinLevel": "Information",
      "Template": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level}] {Message}{NewLine}{Exception}"
    }
  }
}
```

```csharp
builder.Host.AddSerilogHost(configuration);

app.UseSerilogSetup();
```

说明：

- `File.Path` 是相对应用根目录（`AppDomain.CurrentDomain.BaseDirectory`）的目录路径，文件按级别生成 `{级别名}.log`
- 启用 `File` 时默认过滤健康检查请求日志
- 级别名称解析失败时会回退为 `Information`，`Override` 中的非法级别会被跳过
- 该方式会生成 `EasyLogger` 所需的配置快照

## 请求日志中间件

```csharp
// 使用默认模板
app.UseSerilogSetup();

// 自定义请求日志模板
app.UseSerilogSetup("HTTP {RequestMethod} {RequestPath} 状态码 {StatusCode} 耗时 {Elapsed:0.0000} ms");
```

## 独立日志记录器（EasyLogger）

在通过代码配置或自定义配置类初始化后，可以用 `EasyLogger` 按文件名前缀创建独立的日志记录器，复用当前的文件目录、模板、级别、控制台级别、滚动参数、忽略源等配置。相同前缀会缓存复用，重新初始化配置时自动清空缓存。

### Serilog.ILogger 方式

```csharp
// 生成文件: {全局路径}/audit-Information.log、audit-Error.log 等
private readonly Serilog.ILogger _fileLogger = EasyLogger.Create("audit");

_fileLogger.Information("审计日志");
_fileLogger.Error("审计错误日志");
```

### ILogger&lt;T&gt; 方式

```csharp
// 生成文件: {全局路径}/business-Information.log、business-Error.log 等
private readonly ILogger<MyService> _fileLogger = EasyLogger.Create<MyService>("business");

_fileLogger.LogInformation("业务日志");
_fileLogger.LogError("业务错误日志");
```

> **注意**：必须先调用代码配置或自定义配置类方式的 `AddSerilogHost` 完成初始化，否则 `EasyLogger.Create` 会抛出 `InvalidOperationException`。`ClearDefaults()` 后如果既未启用文件日志也未启用控制台输出，`EasyLogger` 创建的记录器将没有输出目标，请至少开启其中一个。

## 注意事项

- 文件输出按日志级别分为 `Verbose.log`、`Debug.log`、`Information.log`、`Warning.log`、`Error.log`、`Fatal.log`（`EasyLogger` 带前缀时为 `{prefix}-{级别名}.log`），内部使用单个异步队列写入
- 健康检查过滤只作用于文件输出，控制台输出不受影响
- 默认日志目录 `/home/logger/{项目名}/` 面向 Linux 部署，Windows 环境建议显式设置 `FilePath`
- `ConfigureLogger` 回调只影响主日志，不会传递给 `EasyLogger`
