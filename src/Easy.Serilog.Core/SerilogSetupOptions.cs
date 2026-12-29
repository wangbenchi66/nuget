using Serilog;
using Serilog.Events;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// 委托配置方式使用的 Serilog 初始化选项
    /// </summary>
    public class SerilogSetupOptions
    {
        /// <summary>
        /// 追加的忽略日志源，在 IgnoredSources（或默认忽略源）基础上叠加
        /// </summary>
        private readonly List<string> _appendedIgnoredSources = new();

        /// <summary>
        /// 追加的健康检查路径前缀，在 HealthCheckPrefixes（或默认前缀）基础上叠加
        /// </summary>
        private readonly List<string> _appendedHealthCheckPrefixes = new();

        /// <summary>
        /// 追加的忽略日志源
        /// </summary>
        internal IReadOnlyList<string> AppendedIgnoredSources => _appendedIgnoredSources;

        /// <summary>
        /// 追加的健康检查路径前缀
        /// </summary>
        internal IReadOnlyList<string> AppendedHealthCheckPrefixes => _appendedHealthCheckPrefixes;

        /// <summary>
        /// 日志文件目录，为 null 时使用默认路径 /home/logger/{项目名}/
        /// </summary>
        public string? FilePath { get; set; }

        /// <summary>
        /// 全局最小日志级别，默认 Information
        /// </summary>
        public LogEventLevel MinimumLevel { get; set; } = SerilogDefaults.DefaultMinimumLevel;

        /// <summary>
        /// 控制台最小日志级别，为 null 时不输出到控制台
        /// </summary>
        public LogEventLevel? ConsoleMinimumLevel { get; set; }

        /// <summary>
        /// 需要忽略的日志源命名空间，为 null 时使用内置默认列表（统一覆盖为 Warning 级别）
        /// <para>直接赋值会替换默认列表，如需在默认列表上追加请使用 AppendIgnoredSources</para>
        /// </summary>
        public IEnumerable<string>? IgnoredSources { get; set; }

        /// <summary>
        /// 输出模板，为 null 时使用默认模板
        /// </summary>
        public string? OutputTemplate { get; set; }

        /// <summary>
        /// 是否启用内置的按级别分文件写入，默认 true
        /// </summary>
        public bool EnableFileLogging { get; set; } = true;

        /// <summary>
        /// 是否启用内置的 Enrich.FromLogContext()，默认 true
        /// </summary>
        public bool EnableLogContextEnrich { get; set; } = true;

        /// <summary>
        /// 日志文件的滚动间隔，默认按天滚动
        /// </summary>
        public RollingInterval RollingInterval { get; set; } = RollingInterval.Day;

        /// <summary>
        /// 保留的日志文件数量，为 null 时使用默认值 10
        /// </summary>
        public int? RetainedFileCountLimit { get; set; }

        /// <summary>
        /// 单个日志文件大小限制（字节），为 null 时使用默认值 10MB
        /// </summary>
        public long? FileSizeLimitBytes { get; set; }

        /// <summary>
        /// 按命名空间覆盖日志级别（在 IgnoredSources 之后应用，优先级更高）
        /// <para>直接赋值会替换已有项，如需叠加请使用 AddLevelOverride 或 AppendLevelOverrides</para>
        /// </summary>
        public Dictionary<string, LogEventLevel>? LevelOverrides { get; set; }

        /// <summary>
        /// 是否过滤健康检查请求日志（/health、/healthz 等），默认 false
        /// <para>过滤仅作用于文件输出，控制台输出不受影响</para>
        /// </summary>
        public bool FilterHealthCheck { get; set; }

        /// <summary>
        /// 健康检查路径前缀列表，为 null 或空时使用默认前缀 /health、/healthz
        /// <para>直接赋值会替换默认前缀，如需在默认前缀上追加请使用 AppendHealthCheckPrefixes</para>
        /// </summary>
        public string[]? HealthCheckPrefixes { get; set; }

        /// <summary>
        /// 额外配置回调：在默认配置文件/控制台/级别覆盖之后执行，可追加富化器、Sink 或修改配置
        /// <para>仅作用于主日志，不会应用到 EasyLogger 创建的独立日志记录器</para>
        /// </summary>
        public Action<LoggerConfiguration>? ConfigureLogger { get; set; }

        /// <summary>
        /// 清空内置的全部默认配置（文件按级别写入、控制台、忽略源、级别覆盖、健康检查过滤、日志上下文富化及此前设置的选项）
        /// <para>请在调用本方法后再设置新的选项值</para>
        /// </summary>
        public void ClearDefaults()
        {
            _appendedIgnoredSources.Clear();
            _appendedHealthCheckPrefixes.Clear();
            FilePath = null;
            MinimumLevel = SerilogDefaults.DefaultMinimumLevel;
            ConsoleMinimumLevel = null;
            IgnoredSources = Array.Empty<string>();
            OutputTemplate = null;
            EnableFileLogging = false;
            EnableLogContextEnrich = false;
            RollingInterval = RollingInterval.Day;
            RetainedFileCountLimit = null;
            FileSizeLimitBytes = null;
            LevelOverrides = null;
            FilterHealthCheck = false;
            HealthCheckPrefixes = null;
            ConfigureLogger = null;
        }

        /// <summary>
        /// 在默认忽略日志源（或 IgnoredSources 已设置的值）基础上追加忽略源
        /// </summary>
        /// <param name="sources">要追加的日志源命名空间</param>
        public void AppendIgnoredSources(params string[] sources)
        {
            if (sources == null)
                return;
            foreach (var source in sources)
            {
                if (!string.IsNullOrWhiteSpace(source))
                    _appendedIgnoredSources.Add(source.Trim());
            }
        }

        /// <summary>
        /// 叠加单个命名空间的日志级别覆盖，已存在同名项时覆盖为新级别
        /// </summary>
        /// <param name="source">日志源命名空间</param>
        /// <param name="level">覆盖后的日志级别</param>
        public void AddLevelOverride(string source, LogEventLevel level)
        {
            if (string.IsNullOrWhiteSpace(source))
                throw new ArgumentException("日志源命名空间不能为空。", nameof(source));
            LevelOverrides ??= new Dictionary<string, LogEventLevel>();
            LevelOverrides[source.Trim()] = level;
        }

        /// <summary>
        /// 叠加多个命名空间的日志级别覆盖，已存在同名项时覆盖为新级别
        /// </summary>
        /// <param name="overrides">命名空间到日志级别的覆盖字典</param>
        public void AppendLevelOverrides(IDictionary<string, LogEventLevel> overrides)
        {
            if (overrides == null)
                return;
            foreach (var item in overrides)
            {
                AddLevelOverride(item.Key, item.Value);
            }
        }

        /// <summary>
        /// 在默认健康检查路径前缀（或 HealthCheckPrefixes 已设置的值）基础上追加前缀
        /// </summary>
        /// <param name="prefixes">要追加的健康检查路径前缀</param>
        public void AppendHealthCheckPrefixes(params string[] prefixes)
        {
            if (prefixes == null)
                return;
            foreach (var prefix in prefixes)
            {
                if (!string.IsNullOrWhiteSpace(prefix))
                    _appendedHealthCheckPrefixes.Add(prefix.Trim());
            }
        }
    }
}
