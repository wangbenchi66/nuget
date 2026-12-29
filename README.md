# nuget包合集
## 1. Serilog配置
线上nuget引入 版本号随时更新
``` xml
<PackageReference Include="Easy.Serilog.Core" Version="2026.9.2" />
```
### 1.1 快速开始（一行配置）
``` csharp
builder.Host.AddSerilogHost();
app.UseSerilogSetup();
```
默认行为：按日志级别分别写入 `/home/logger/{小写项目名}/{级别名}.log`，异步写入、按天滚动、保留 10 个文件、单文件 10MB，不输出控制台，内置框架日志源降为 Warning 级别。

### 1.2 代码配置
#### 选项委托方式（推荐）
``` csharp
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

    // 过滤健康检查请求日志（仅作用于文件输出）
    options.FilterHealthCheck = true;
    options.HealthCheckPrefixes = new[] { "/health", "/healthz", "/ready" };

    // 额外配置回调：在默认配置之后执行，可追加富化器、Sink 或修改配置
    options.ConfigureLogger = lc => lc.Enrich.WithProperty("Service", "demo");
});
```
#### 清空默认配置后重新设置
``` csharp
builder.Host.AddSerilogHost(options =>
{
    options.ClearDefaults();
    options.MinimumLevel = LogEventLevel.Information;
    options.ConfigureLogger = lc => lc.WriteTo.Console();
});
```
#### 在默认配置上叠加
``` csharp
builder.Host.AddSerilogHost(options =>
{
    options.AppendIgnoredSources("System.Net.Http", "System.Net.Sockets");
    options.AddLevelOverride("Microsoft", LogEventLevel.Error);
    options.AppendLevelOverrides(new Dictionary<string, LogEventLevel>
    {
        ["System"] = LogEventLevel.Warning
    });
    options.FilterHealthCheck = true;
    options.AppendHealthCheckPrefixes("/ready", "/live");
});
```
#### Serilog 原生委托方式
``` csharp
// 完全自定义 LoggerConfiguration，不走默认配置，也不初始化 EasyLogger 所需快照
builder.Host.AddSerilogHost((ctx, lc) =>
{
    lc.MinimumLevel.Information()
      .WriteTo.Console()
      .WriteTo.File("logs/log.txt");
});
```
#### 旧版可选参数方式（保留）
``` csharp
builder.Host.AddSerilogHost(filePath, minimumLevel, consoleMinimumLevel, ignoredSources, outputTemplate);
```
#### 追加默认忽略源
``` csharp
// 需在 AddSerilogHost 之前调用
SerilogDefaults.AddDefaultIgnoredSources("System.Net.Http");
```
#### 方式二（官方Json配置方式）
``` csharp
builder.Host.AddSerilogHostJson(configuration);
```
#### 方式三（自定义Json配置方式）
``` json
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
```
``` csharp
builder.Host.AddSerilogHost(configuration);
app.UseSerilogSetup();
```
说明：`File.Path` 为相对应用根目录的目录路径，按级别生成 `{级别名}.log`；启用 `File` 时默认过滤健康检查请求日志；该方式会生成 `EasyLogger` 所需快照。

### 1.3 请求日志中间件
``` csharp
app.UseSerilogSetup();
// 自定义请求日志模板
app.UseSerilogSetup("HTTP {RequestMethod} {RequestPath} 状态码 {StatusCode} 耗时 {Elapsed:0.0000} ms");
```

### 1.4 独立日志记录器（EasyLogger）
``` csharp
// Serilog.ILogger 方式，生成 audit-Information.log 等
private readonly Serilog.ILogger _fileLogger = EasyLogger.Create("audit");

// ILogger<T> 方式，生成 business-Information.log 等
private readonly ILogger<MyService> _fileLogger = EasyLogger.Create<MyService>("business");
```
必须先通过代码配置或自定义配置类方式完成初始化，否则 `EasyLogger.Create` 会抛出 `InvalidOperationException`。`ClearDefaults()` 后请至少开启文件日志或控制台输出。`ConfigureLogger` 回调只作用于主日志，不会传递给 `EasyLogger`。

完整说明见 `src/Easy.Serilog.Core/README.md`。
## 2. NLog配置(两种配置模式，一种nlog.config配置文件，一种json配置) 感觉还是serilog更好用
线上nuget引入 版本号随时更新
``` xml
<PackageReference Include="WBC66.NLog.Core" Version="	2024.10.25" />
```
### 2.1 NLog配置文件(xml方式)
``` xml
<?xml version="1.0" encoding="utf-8" ?>
<nlog xmlns="http://www.nlog-project.org/schemas/NLog.xsd"
      xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
      autoReload="true"
      throwConfigExceptions="true">
	<extensions>
		<add assembly="NLog.Web.AspNetCore"/>
		<add assembly="NLog.Targets.ElasticSearch"/>
	</extensions>

	<targets>
		<target name="logfile" xsi:type="File" fileName="./log/${shortdate}_${level}.log"
				layout="${longdate}|${level:uppercase=true}|${logger}|${message}|${exception:format=tostring}" />
		<target name="logconsole" xsi:type="Console"
				layout="${longdate}|${level:uppercase=true}|${logger}|${message}|${exception:format=tostring}" />
		<!-- ElasticSearch发送-->
		<target xsi:type="ElasticSearch" name="els" index="test-dev-${date:format=yyyy.MM}" uri="http://k8s.els.com"
				layout="${longdate}|${level:uppercase=true}|${logger}|${message}|${exception:format=tostring}"/>
	</targets>

	<rules>
		<!-- 忽略Microsoft的日志 -->
		<logger name="Microsoft.*" minlevel="Trace" final="true" />
		<!-- 所有日志输出到控制台和文件 -->
		<logger name="*" minlevel="Info" writeTo="logfile" />
		<logger name="*" minlevel="Info" writeTo="els" />
	</rules>
</nlog>
```
### 2.2 NLog配置
``` csharp
builder.Host.AddNLogHost();
```
### 2.3 NLog配置文件(json方式)
``` json
"NLog": {
    "autoReload": true,
    "throwConfigExceptions": true,
    "extensions": [
      {
        "assembly": "NLog.Web.AspNetCore"
      },
      {
        "assembly": "NLog.Targets.ElasticSearch"
      }
    ],
    "targets": {
      "logfile": {
        "type": "File",
        "fileName": "./log/${shortdate}_${level}.log",
        "layout": "${longdate}|${level:uppercase=true}|${logger}|${message}|${exception:format=tostring}"
      },
      "logconsole": {
        "type": "Console",
        "layout": "${longdate}|${level:uppercase=true}|${logger}|${message}|${exception:format=tostring}"
      },
      "els": {
        "type": "ElasticSearch",
        "index": "test-dev-${date:format=yyyy.MM}",
        "uri": "http://k8s.els.com",
        "layout": "${longdate}|${level:uppercase=true}|${logger}|${message}|${exception:format=tostring}"
      }
    },
    "rules": [
      {
        "logger": "Microsoft.*",
        "minlevel": "Trace",
        "final": true
      },
      {
        "logger": "*",
        "minlevel": "Info",
        "writeTo": "logfile"
      },
      {
        "logger": "*",
        "minlevel": "Info",
        "writeTo": "els"
      }
    ]
  }
```
### 2.4 NLog配置
``` csharp
builder.AddNLogSteup(configuration);
```

## 3. [SqlSugar配置](./src/Easy.SqlSugar.Core/README.md)
## 4. [EF配置](./src/Easy.EF.Core/README.md)
## 5. [Autofac配置](./src/WBC66.Autofac.Core/README.md)
## 6. [Aop缓存配置](./src/WBC66.Cache.Core/README.md)

## 7. 过滤器,中间件
### 7.1. 过滤器
``` csharp
//幂等性过滤器
builder.Services.AddControllers(options =>
{
    //添加自定义的缓存过滤器 需要配合第六段的Aop使用
    options.Filters.Add<CacheResultFilter>();
    //添加自定义的幂等性过滤器
    options.Filters.Add<IdempotentFilter>();
});
```
### 7.2. 中间件
``` csharp
//添加自定义的中间件
app.UseMiddleware<LogMiddleware>();//添加日志中间件
app.UseMiddleware<ExceptionMiddleware>();//添加异常处理中间件
app.UseMiddleware<CurrentLimitingMiddleware>(1, 1);//添加限流中间件 1个线程 1个并发
```

## 8. [通用扩展类](./src/Easy.Common.Core/README.md)