# Easy.Serilog.Core 使用说明

基于 Serilog 的日志封装，支持一行默认配置、委托配置（可结合配置文件绑定）、按级别分文件写入、控制台输出，以及按前缀创建独立日志记录器 `EasyLogger`。

## 安装

```xml
<PackageReference Include="Easy.Serilog.Core" Version="2026.12.31.1" />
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

### 4. 委托配置 + 配置文件（配置文件驱动）

选项值放在 `appsettings.json`，同时在代码里用委托处理**配置文件中无法表达的内容**（如 `ConfigureLogger`、`AppendIgnoredSources` 等方法调用）。

配置文件（节名称可自定义，这里用 `SerilogSetup`，属性名与 `SerilogSetupOptions` 保持一致；`appsettings.json` 支持 `//` 注释）：

```json
{
  "SerilogSetup": {
    // 日志目录；不配置或配置为 null / 空字符串时使用默认路径 SerilogDefaults.DefaultFilePath（/home/logger/{小写项目名}）
    "FilePath": "logs",
    // 全局最小日志级别：Verbose / Debug / Information / Warning / Error / Fatal，不配置默认 Information
    "MinimumLevel": "Information",
    // 控制台最小日志级别；不配置或写 null 表示不输出到控制台
    "ConsoleMinimumLevel": "Information",
    // 输出模板；不配置使用内置默认模板
    "OutputTemplate": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level}] {Message}{NewLine}{Exception}",
    // 是否启用按级别分文件写入，默认 true
    "EnableFileLogging": true,
    // 是否启用 Enrich.FromLogContext()，默认 true
    "EnableLogContextEnrich": true,
    // 日志文件滚动间隔：Infinite / Year / Month / Day / Hour / Minute，默认 Day
    "RollingInterval": "Day",
    // 保留的日志文件数量，不配置默认 10
    "RetainedFileCountLimit": 30,
    // 单个日志文件大小上限（字节），这里是 50MB；不配置默认 10MB
    "FileSizeLimitBytes": 52428800,
    // 忽略的日志源命名空间，统一降为 Warning；配置后会替换内置默认列表
    "IgnoredSources": [ "Microsoft", "System" ],
    // 按命名空间覆盖日志级别，优先级高于 IgnoredSources
    "LevelOverrides": {
      "Microsoft.AspNetCore": "Warning",
      "System.Net.Http": "Error"
    },
    // 是否过滤健康检查请求日志（仅作用于文件输出），默认 false
    "FilterHealthCheck": true,
    // 健康检查路径前缀；不配置默认 /health、/healthz
    "HealthCheckPrefixes": [ "/health", "/healthz", "/ready" ]
  }
}
```

最精简的配置（只覆盖需要的项，其余全部使用默认值）：

```json
{
  "SerilogSetup": {
    // 不配置 FilePath 时使用默认路径 /home/logger/{小写项目名}
    "ConsoleMinimumLevel": "Information" // 开启控制台输出；不写或写 null 则不输出控制台
  }
}
```

代码中使用 `Bind` 绑定到现有选项对象，再通过委托补充配置文件无法表达的设置：

```csharp
builder.Host.AddSerilogHost(options =>
{
    // 将配置文件中的节点绑定到选项，未配置的属性保持默认值
    builder.Configuration.GetSection("SerilogSetup").Bind(options);

    // 在配置文件配置的基础上，用委托补充方法调用或回调
    options.AppendIgnoredSources("System.Net.Http", "System.Net.Sockets");
    options.AddLevelOverride("Microsoft.EntityFrameworkCore", LogEventLevel.Warning);
    options.ConfigureLogger = lc => lc.Enrich.WithProperty("Service", "demo");
});
```

说明：

- 不配置的属性保持 `SerilogSetupOptions` 的默认值；`FilePath` 不配置（或为 `null`/空字符串）时使用 `SerilogDefaults.DefaultFilePath`，`ConsoleMinimumLevel` 不配置（或为 `null`）时不输出控制台
- JSON 中枚举类型（`MinimumLevel`、`ConsoleMinimumLevel`、`RollingInterval` 以及 `LevelOverrides` 的值）直接写级别/间隔名称字符串即可
- `IgnoredSources` 在 JSON 中配置是**替换**默认忽略源；想保留默认列表并追加，请改用代码中的 `options.AppendIgnoredSources(...)`
- `ConfigureLogger`、`ClearDefaults()`、`AddLevelOverride`、`AppendLevelOverrides`、`AppendHealthCheckPrefixes` 等方法无法写入 JSON，需在委托中调用
- `Bind` 是 `Microsoft.Extensions.Configuration.Binder` 的扩展方法，ASP.NET Core 项目默认已包含；控制台/非 Web 项目使用时需引用该包
- 这种委托绑定方式会生成 `EasyLogger` 所需的配置快照，因此也能正常使用 `EasyLogger`

### 5. Serilog 原生委托

完全自定义 `LoggerConfiguration`，不走内置默认配置。注意：该方式不会初始化 `EasyLogger` 所需的配置快照，需要使用 `EasyLogger` 时请用选项委托方式。

```csharp
builder.Host.AddSerilogHost((ctx, lc) =>
{
    lc.MinimumLevel.Information()
      .WriteTo.Console()
      .WriteTo.File("logs/log.txt");
});
```

### 6. 旧版可选参数方式（保留）

```csharp
// 参数依次为：日志目录、全局级别、控制台级别、忽略源、输出模板
builder.Host.AddSerilogHost(filePath, minimumLevel, consoleMinimumLevel, ignoredSources, outputTemplate);
```

### 7. 追加默认忽略源

`SerilogDefaults.AddDefaultIgnoredSources` 用于在不修改库代码的情况下追加默认忽略源，需在 `AddSerilogHost` 之前调用：

```csharp
SerilogDefaults.AddDefaultIgnoredSources("System.Net.Http", "System.Net.Sockets");
```

## 请求日志中间件

```csharp
// 使用默认模板
app.UseSerilogSetup();

// 自定义请求日志模板
app.UseSerilogSetup("HTTP {RequestMethod} {RequestPath} 状态码 {StatusCode} 耗时 {Elapsed:0.0000} ms");
```

## 独立日志记录器（EasyLogger）

在通过代码配置或「委托 + 配置文件」方式初始化后，可以用 `EasyLogger` 按文件名前缀创建独立的日志记录器，复用当前的文件目录、模板、级别、控制台级别、滚动参数、忽略源等配置。相同前缀会缓存复用，重新初始化配置时自动清空缓存。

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

> **注意**：必须先调用代码配置或「委托 + 配置文件」方式的 `AddSerilogHost` 完成初始化，否则 `EasyLogger.Create` 会抛出 `InvalidOperationException`。`ClearDefaults()` 后如果既未启用文件日志也未启用控制台输出，`EasyLogger` 创建的记录器将没有输出目标，请至少开启其中一个。

## 注意事项

- 文件输出按日志级别分为 `Verbose.log`、`Debug.log`、`Information.log`、`Warning.log`、`Error.log`、`Fatal.log`（`EasyLogger` 带前缀时为 `{prefix}-{级别名}.log`），内部使用单个异步队列写入
- 健康检查过滤只作用于文件输出，控制台输出不受影响
- 默认日志目录 `/home/logger/{项目名}/` 面向 Linux 部署，Windows 环境建议显式设置 `FilePath`
- `ConfigureLogger` 回调只影响主日志，不会传递给 `EasyLogger`
