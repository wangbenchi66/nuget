using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// Serilog 日志服务封装，提供三种配置方式和请求日志中间件
    /// </summary>
    public static class SerilogHostSetup
    {
        #region 方式一：代码配置（最简单，开箱即用）

        /// <summary>
        /// 添加 Serilog 日志服务（代码配置方式）
        /// <para>按日志级别分文件写入，支持异步写入、按天滚动、自动清理</para>
        /// </summary>
        /// <param name="builder">宿主构建器</param>
        /// <param name="filePath">日志文件目录，为 null 时使用默认路径 /home/logger/{项目名}/</param>
        /// <param name="minimumLevel">全局最小日志级别，默认 Information</param>
        /// <param name="consoleMinimumLevel">控制台最小日志级别，为 null 时不输出到控制台</param>
        /// <param name="ignoredSources">需要忽略的日志源命名空间，为 null 时使用内置默认列表</param>
        /// <param name="outputTemplate">输出模板，为 null 时使用默认模板</param>
        public static void AddSerilogHost(this IHostBuilder builder,
                                          string? filePath = null,
                                          LogEventLevel minimumLevel = LogEventLevel.Information,
                                          LogEventLevel? consoleMinimumLevel = null,
                                          IEnumerable<string>? ignoredSources = null,
                                          string? outputTemplate = null)
        {
            var options = new SerilogSetupOptions
            {
                FilePath = filePath,
                MinimumLevel = minimumLevel,
                ConsoleMinimumLevel = consoleMinimumLevel,
                IgnoredSources = ignoredSources,
                OutputTemplate = outputTemplate
            };
            AddSerilogHostInternal(builder, options);
        }

        /// <summary>
        /// 添加 Serilog 日志服务（委托配置选项方式）
        /// <para>按日志级别分文件写入，支持异步写入、按天滚动、自动清理</para>
        /// </summary>
        /// <param name="builder">宿主构建器</param>
        /// <param name="configureOptions">选项配置委托，可设置日志目录、级别、控制台级别、忽略源和输出模板</param>
        public static void AddSerilogHost(this IHostBuilder builder, Action<SerilogSetupOptions> configureOptions)
        {
            if (configureOptions == null)
                throw new ArgumentNullException(nameof(configureOptions), "配置选项委托不能为空。");

            var options = new SerilogSetupOptions();
            configureOptions(options);
            AddSerilogHostInternal(builder, options);
        }

        /// <summary>
        /// 添加 Serilog 日志服务（Serilog 原生委托方式，完全自定义 LoggerConfiguration）
        /// <para>不会初始化 EasyLogger 所需的全局配置，如需使用 EasyLogger 请使用选项委托重载；日志生命周期由 Serilog 宿主集成管理，宿主释放时自动刷新</para>
        /// </summary>
        /// <param name="builder">宿主构建器</param>
        /// <param name="configureLogger">Serilog 原生配置委托，参数为宿主上下文和 LoggerConfiguration</param>
        public static void AddSerilogHost(this IHostBuilder builder, Action<HostBuilderContext, LoggerConfiguration> configureLogger)
        {
            if (configureLogger == null)
                throw new ArgumentNullException(nameof(configureLogger), "日志配置委托不能为空。");

            builder.UseSerilog((ctx, lc) =>
            {
                configureLogger(ctx, lc);
            });
        }

        /// <summary>
        /// 根据选项构建并注册 Serilog 日志服务，同时保存供 EasyLogger 复用的全局配置
        /// </summary>
        /// <param name="builder">宿主构建器</param>
        /// <param name="options">Serilog 初始化选项</param>
        private static void AddSerilogHostInternal(IHostBuilder builder, SerilogSetupOptions options)
        {
            // 处理文件路径
            var filePath = string.IsNullOrWhiteSpace(options.FilePath)
                ? SerilogDefaults.DefaultFilePath
                : options.FilePath;
            if (!filePath.EndsWith(Path.DirectorySeparatorChar))
                filePath += Path.DirectorySeparatorChar;

            var sources = MergeIgnoredSources(options);
            var template = string.IsNullOrWhiteSpace(options.OutputTemplate)
                ? SerilogDefaults.DefaultOutputTemplate
                : options.OutputTemplate;
            var minimumLevel = options.MinimumLevel;
            var consoleMinimumLevel = options.ConsoleMinimumLevel;

            var rollingInterval = options.RollingInterval;
            var retainedFileCountLimit = options.RetainedFileCountLimit ?? SerilogDefaults.DefaultRetainedFileCountLimit;
            var fileSizeLimitBytes = options.FileSizeLimitBytes ?? SerilogDefaults.DefaultFileSizeLimitBytes;
            var levelOverrides = options.LevelOverrides;
            var filterHealthCheck = options.FilterHealthCheck;
            var healthCheckPrefixes = ResolveHealthCheckPrefixes(options);

            // 保存配置供 EasyLogger 复用，并清空 EasyLogger 缓存
            SerilogDefaults.SetRuntimeConfig(new SerilogRuntimeConfig
            {
                FilePath = filePath,
                OutputTemplate = template,
                MinimumLevel = minimumLevel,
                ConsoleMinimumLevel = consoleMinimumLevel,
                RollingInterval = rollingInterval,
                RetainedFileCountLimit = retainedFileCountLimit,
                FileSizeLimitBytes = fileSizeLimitBytes,
                FilterHealthCheck = filterHealthCheck,
                HealthCheckPrefixes = healthCheckPrefixes,
                EnableFileLogging = options.EnableFileLogging,
                EnableLogContextEnrich = options.EnableLogContextEnrich,
                IgnoredSources = sources,
                LevelOverrides = levelOverrides
            });

            var loggerConfig = new LoggerConfiguration();
            if (options.EnableLogContextEnrich)
                loggerConfig = loggerConfig.Enrich.FromLogContext();

            loggerConfig = loggerConfig
                .MinimumLevel.Is(minimumLevel)
                .ConfigureConsole(template, consoleMinimumLevel);

            if (options.EnableFileLogging)
            {
                loggerConfig = loggerConfig.ConfigureFileByLevel(filePath, template,
                    rollingInterval: rollingInterval,
                    retainedFileCountLimit: retainedFileCountLimit,
                    fileSizeLimitBytes: fileSizeLimitBytes,
                    filterHealthCheck: filterHealthCheck,
                    healthCheckPrefixes: healthCheckPrefixes);
            }

            loggerConfig = loggerConfig
                .ApplyIgnoredSources(sources)
                .ApplyLevelOverrides(levelOverrides);

            // 应用额外的配置回调，允许追加富化器、Sink 或修改配置
            options.ConfigureLogger?.Invoke(loggerConfig);

            Log.Logger = loggerConfig.CreateLogger();

            builder.UseSerilog();

            // 启动确认日志
            Log.Information("[Serilog] 日志初始化完成，文件路径: {FilePath}，全局级别: {Level}", filePath, minimumLevel);
        }

        /// <summary>
        /// 合并 IgnoredSources 与追加的忽略源，去掉空白项和重复项
        /// </summary>
        /// <param name="options">Serilog 初始化选项</param>
        /// <returns>最终生效的忽略源数组</returns>
        private static string[] MergeIgnoredSources(SerilogSetupOptions options)
        {
            var baseSources = options.IgnoredSources?.ToArray() ?? SerilogDefaults.DefaultIgnoredSources.ToArray();
            return baseSources
                .Concat(options.AppendedIgnoredSources)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Distinct()
                .ToArray();
        }

        /// <summary>
        /// 解析最终生效的健康检查路径前缀：HealthCheckPrefixes（或默认前缀）叠加追加项
        /// </summary>
        /// <param name="options">Serilog 初始化选项</param>
        /// <returns>规范化后的前缀数组，为空时返回 null 表示使用默认前缀</returns>
        private static string[]? ResolveHealthCheckPrefixes(SerilogSetupOptions options)
        {
            var basePrefixes = options.HealthCheckPrefixes ?? HealthCheckFilter.DefaultHealthCheckPrefixes;
            var result = basePrefixes
                .Concat(options.AppendedHealthCheckPrefixes)
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .Distinct()
                .ToArray();
            return result.Length == 0 ? null : result;
        }

        /// <summary>
        /// 配置控制台输出
        /// </summary>
        /// <param name="logger">日志配置</param>
        /// <param name="outputTemplate">输出模板</param>
        /// <param name="minimumLevel">最小日志级别，null 表示不启用控制台</param>
        /// <returns>日志配置（链式调用）</returns>
        private static LoggerConfiguration ConfigureConsole(this LoggerConfiguration logger,
                                                            string outputTemplate,
                                                            LogEventLevel? minimumLevel = null)
        {
            if (minimumLevel == null)
                return logger;

            return logger.WriteTo.Console(
                restrictedToMinimumLevel: minimumLevel.Value,
                outputTemplate: outputTemplate);
        }

        /// <summary>
        /// 按日志级别分别写入独立文件（异步、按天滚动、保留指定天数）
        /// </summary>
        /// <param name="logger">日志配置</param>
        /// <param name="basePath">日志文件目录</param>
        /// <param name="outputTemplate">输出模板</param>
        /// <param name="filePrefix">文件名前缀，为 null 时直接用级别名作为文件名</param>
        /// <param name="rollingInterval">日志文件滚动间隔，默认按天滚动</param>
        /// <param name="retainedFileCountLimit">保留的日志文件数量</param>
        /// <param name="fileSizeLimitBytes">单个日志文件大小限制（字节）</param>
        /// <param name="filterHealthCheck">是否过滤健康检查请求日志</param>
        /// <param name="healthCheckPrefixes">健康检查路径前缀，为 null 时使用默认前缀</param>
        /// <returns>日志配置（链式调用）</returns>
        internal static LoggerConfiguration ConfigureFileByLevel(this LoggerConfiguration logger,
                                                                  string basePath,
                                                                  string outputTemplate,
                                                                  string? filePrefix = null,
                                                                  RollingInterval rollingInterval = RollingInterval.Day,
                                                                  int retainedFileCountLimit = SerilogDefaults.DefaultRetainedFileCountLimit,
                                                                  long fileSizeLimitBytes = SerilogDefaults.DefaultFileSizeLimitBytes,
                                                                  bool filterHealthCheck = false,
                                                                  string[]? healthCheckPrefixes = null)
        {
            // 统一使用一个文件子 Logger：健康检查过滤只挂载一次，内部共用单个异步队列按级别分发到各自文件
            return logger.WriteTo.Logger(lc =>
            {
                if (filterHealthCheck)
                    lc.Filter.With(new HealthCheckFilter(healthCheckPrefixes));

                lc.WriteTo.Async(a =>
                {
                    foreach (var level in SerilogDefaults.AllLevels)
                    {
                        var levelName = level.ToString();
                        // 有前缀时生成 "prefix-Information.log"，无前缀时生成 "Information.log"
                        var fileName = string.IsNullOrWhiteSpace(filePrefix)
                            ? $"{levelName}.log"
                            : $"{filePrefix}-{levelName}.log";
                        var currentLevel = level;

                        a.Conditional(
                            e => e.Level == currentLevel,
                            w => w.File(
                                path: Path.Combine(basePath, fileName),
                                rollingInterval: rollingInterval,
                                retainedFileCountLimit: retainedFileCountLimit,
                                fileSizeLimitBytes: fileSizeLimitBytes,
                                rollOnFileSizeLimit: true,
                                encoding: System.Text.Encoding.UTF8,
                                shared: true,
                                outputTemplate: outputTemplate));
                    }
                });
            });
        }

        /// <summary>
        /// 忽略或降低指定命名空间的日志级别（设置为 Warning 级别减少输出）
        /// </summary>
        /// <param name="config">日志配置</param>
        /// <param name="sources">要忽略的日志源命名空间列表</param>
        /// <returns>日志配置（链式调用）</returns>
        private static LoggerConfiguration ApplyIgnoredSources(this LoggerConfiguration config,
                                                                IEnumerable<string> sources)
        {
            foreach (var source in sources)
                config = config.MinimumLevel.Override(source, LogEventLevel.Warning);
            return config;
        }

        /// <summary>
        /// 按命名空间覆盖日志级别（在 IgnoredSources 之后应用，优先级更高）
        /// </summary>
        /// <param name="config">日志配置</param>
        /// <param name="overrides">命名空间到日志级别的覆盖字典</param>
        /// <returns>日志配置（链式调用）</returns>
        private static LoggerConfiguration ApplyLevelOverrides(this LoggerConfiguration config,
                                                                Dictionary<string, LogEventLevel>? overrides)
        {
            if (overrides == null || overrides.Count == 0)
                return config;
            foreach (var item in overrides)
                config = config.MinimumLevel.Override(item.Key, item.Value);
            return config;
        }

        #endregion 方式一：代码配置（最简单，开箱即用）

        #region 方式二：官方 JSON 配置

        /// <summary>
        /// 添加 Serilog 日志服务（官方 JSON 配置方式）
        /// <para>完全使用 Serilog 官方的 appsettings.json 配置格式；日志生命周期由 Serilog 宿主集成管理，不支持 EasyLogger</para>
        /// </summary>
        /// <remarks>
        /// 完整 JSON 配置示例：https://github.com/serilog/serilog-settings-configuration/blob/dev/sample/Sample/appsettings.json
        /// </remarks>
        /// <param name="builder">宿主构建器</param>
        /// <param name="configuration">应用配置</param>
        public static void AddSerilogHostJson(this IHostBuilder builder, IConfiguration configuration)
        {
            builder.UseSerilog((ctx, lc) =>
            {
                lc.ReadFrom.Configuration(ctx.Configuration);
            });
        }

        #endregion 方式二：官方 JSON 配置

        #region 方式三：自定义配置类

        /// <summary>
        /// 添加 Serilog 日志服务（自定义配置类方式）
        /// <para>从 appsettings.json 的 "Serilog" 节绑定到 SerilogOptions 配置类</para>
        /// </summary>
        /// <param name="builder">宿主构建器</param>
        /// <param name="configuration">配置管理器</param>
        public static void AddSerilogHost(this IHostBuilder builder, ConfigurationManager configuration)
        {
            var options = configuration.GetSection(SerilogOptions.Position).Get<SerilogOptions>();
            if (options == null)
                return;

            var loggerConfig = new LoggerConfiguration()
                .Enrich.FromLogContext()
                .ConfigureMinimumLevel(options);

            // 文件日志配置
            if (options.File != null)
                loggerConfig = loggerConfig.ConfigureFileFromOptions(options.File);

            // 控制台日志配置
            if (options.Console != null)
                loggerConfig = loggerConfig.ConfigureConsoleFromOptions(options.Console);

            Log.Logger = loggerConfig.CreateLogger();
            builder.UseSerilog();
            // 生成配置快照供 EasyLogger 复用
            SerilogDefaults.SetRuntimeConfig(CreateRuntimeConfigFromOptions(options));
        }

        /// <summary>
        /// 根据自定义配置类生成运行期配置快照，供 EasyLogger 复用
        /// </summary>
        /// <param name="options">Serilog 配置选项</param>
        /// <returns>运行期配置快照</returns>
        private static SerilogRuntimeConfig CreateRuntimeConfigFromOptions(SerilogOptions options)
        {
            var minimumLevel = ParseLogLevel(options.MinimumLevel);
            var file = options.File;
            var enableFileLogging = file != null;
            var basePath = file == null
                ? SerilogDefaults.DefaultFilePath
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file.Path);
            if (!basePath.EndsWith(Path.DirectorySeparatorChar))
                basePath += Path.DirectorySeparatorChar;

            var template = file != null && !string.IsNullOrWhiteSpace(file.OutputTemplate)
                ? file.OutputTemplate!
                : SerilogDefaults.DefaultOutputTemplate;

            LogEventLevel? consoleMinimumLevel = options.Console != null && options.Console.Enabled
                ? ParseLogLevel(options.Console.MinLevel)
                : null;

            Dictionary<string, LogEventLevel>? overrides = null;
            if (options.Override != null)
            {
                foreach (var item in options.Override)
                {
                    if (TryParseLogLevel(item.Value, out var level))
                    {
                        overrides ??= new Dictionary<string, LogEventLevel>();
                        overrides[item.Key] = level;
                    }
                }
            }

            return new SerilogRuntimeConfig
            {
                FilePath = basePath,
                OutputTemplate = template,
                MinimumLevel = minimumLevel,
                ConsoleMinimumLevel = consoleMinimumLevel,
                RollingInterval = file?.RollingInterval ?? RollingInterval.Day,
                RetainedFileCountLimit = file?.RetainedFileCountLimit ?? SerilogDefaults.DefaultRetainedFileCountLimit,
                FileSizeLimitBytes = file?.FileSizeLimitBytes ?? SerilogDefaults.DefaultFileSizeLimitBytes,
                FilterHealthCheck = true,
                HealthCheckPrefixes = null,
                EnableFileLogging = enableFileLogging,
                EnableLogContextEnrich = true,
                IgnoredSources = Array.Empty<string>(),
                LevelOverrides = overrides
            };
        }

        /// <summary>
        /// 最小日志级别配置（来自配置类）
        /// </summary>
        /// <param name="logger">日志配置</param>
        /// <param name="options">Serilog 配置选项</param>
        /// <returns>日志配置（链式调用）</returns>
        private static LoggerConfiguration ConfigureMinimumLevel(this LoggerConfiguration logger,
                                                                  SerilogOptions options)
        {
            logger.MinimumLevel.Is(ParseLogLevel(options.MinimumLevel));

            if (options.Override != null && options.Override.Any())
            {
                foreach (var item in options.Override)
                {
                    // 非法级别名跳过，避免配置写错导致应用启动失败
                    if (TryParseLogLevel(item.Value, out var level))
                    {
                        logger.MinimumLevel.Override(item.Key, level);
                    }
                }
            }
            return logger;
        }

        /// <summary>
        /// 安全解析日志级别字符串，非法时返回回退级别
        /// </summary>
        /// <param name="value">日志级别字符串</param>
        /// <param name="fallback">解析失败时返回的回退级别</param>
        /// <returns>解析得到的日志级别或回退级别</returns>
        private static LogEventLevel ParseLogLevel(string? value, LogEventLevel fallback = LogEventLevel.Information)
        {
            return TryParseLogLevel(value, out var level) ? level : fallback;
        }

        /// <summary>
        /// 尝试解析日志级别字符串（忽略大小写，且必须是已定义的级别）
        /// </summary>
        /// <param name="value">日志级别字符串</param>
        /// <param name="level">解析成功时的日志级别，失败时为默认值</param>
        /// <returns>解析成功返回 true，否则返回 false</returns>
        private static bool TryParseLogLevel(string? value, out LogEventLevel level)
        {
            if (!string.IsNullOrWhiteSpace(value)
                && Enum.TryParse<LogEventLevel>(value.Trim(), ignoreCase: true, out var parsed)
                && Enum.IsDefined(typeof(LogEventLevel), parsed))
            {
                level = parsed;
                return true;
            }
            level = default;
            return false;
        }

        /// <summary>
        /// 文件日志配置（来自配置类，复用按级别分文件的统一实现）
        /// </summary>
        /// <param name="logger">日志配置</param>
        /// <param name="options">文件配置选项</param>
        /// <returns>日志配置（链式调用）</returns>
        private static LoggerConfiguration ConfigureFileFromOptions(this LoggerConfiguration logger,
                                                                     FileOptions options)
        {
            var basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, options.Path);
            var template = string.IsNullOrWhiteSpace(options.OutputTemplate)
                ? SerilogDefaults.DefaultOutputTemplate
                : options.OutputTemplate;
            var retainedCount = options.RetainedFileCountLimit ?? SerilogDefaults.DefaultRetainedFileCountLimit;
            var sizeLimit = options.FileSizeLimitBytes ?? SerilogDefaults.DefaultFileSizeLimitBytes;

            return logger.ConfigureFileByLevel(basePath, template,
                rollingInterval: options.RollingInterval,
                retainedFileCountLimit: retainedCount,
                fileSizeLimitBytes: sizeLimit,
                filterHealthCheck: true);
        }

        /// <summary>
        /// 控制台日志配置（来自配置类）
        /// </summary>
        /// <param name="logger">日志配置</param>
        /// <param name="options">控制台配置选项</param>
        /// <returns>日志配置（链式调用）</returns>
        private static LoggerConfiguration ConfigureConsoleFromOptions(this LoggerConfiguration logger,
                                                                       ConsoleOptions options)
        {
            if (!options.Enabled)
                return logger;

            var template = string.IsNullOrWhiteSpace(options.Template)
                ? SerilogDefaults.DefaultOutputTemplate
                : options.Template;

            return logger.WriteTo.Console(
                restrictedToMinimumLevel: ParseLogLevel(options.MinLevel),
                outputTemplate: template);
        }

        #endregion 方式三：自定义配置类

        #region 中间件

        /// <summary>
        /// 添加 Serilog HTTP 请求日志中间件
        /// </summary>
        /// <param name="app">应用构建器</param>
        /// <param name="messageTemplate">自定义请求日志模板，为 null 时使用默认模板</param>
        public static void UseSerilogSetup(this IApplicationBuilder app, string? messageTemplate = null)
        {
            var template = string.IsNullOrWhiteSpace(messageTemplate)
                ? SerilogDefaults.DefaultRequestLogTemplate
                : messageTemplate;

            app.UseSerilogRequestLogging(p => { p.MessageTemplate = template; });
        }

        #endregion 中间件
    }
}
