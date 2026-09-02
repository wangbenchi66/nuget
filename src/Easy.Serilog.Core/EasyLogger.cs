using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;
using Serilog.Sinks.File;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// 简易日志工厂，复用 AddSerilogHost 的全局配置，按文件名前缀创建独立 Logger
    /// </summary>
    public static class EasyLogger
    {
        /// <summary>
        /// 创建独立的日志记录器，按级别分文件写入
        /// </summary>
        /// <param name="filePrefix">文件名前缀，生成文件如 {prefix}-Information.log</param>
        /// <returns>Serilog.ILogger 实例</returns>
        /// <exception cref="InvalidOperationException">未调用 AddSerilogHost 初始化时抛出</exception>
        public static global::Serilog.ILogger Create(string filePrefix)
        {
            if (!SerilogHostSetup.IsInitialized)
                throw new InvalidOperationException("请先调用 AddSerilogHost 初始化日志配置后再使用 EasyLogger.Create");

            if (string.IsNullOrWhiteSpace(filePrefix))
                throw new ArgumentException("文件名前缀不能为空", nameof(filePrefix));

            var filePath = SerilogHostSetup.GlobalFilePath!;
            var template = SerilogHostSetup.GlobalOutputTemplate!;
            var consoleMinimumLevel = SerilogHostSetup.GlobalConsoleMinimumLevel;
            var ignoredSources = SerilogHostSetup.GlobalIgnoredSources!;

            var config = new LoggerConfiguration()
                .MinimumLevel.Is(consoleMinimumLevel ?? LogEventLevel.Information);

            // 按级别分文件，文件名格式：{prefix}-{Level}.log
            foreach (var level in (LogEventLevel[])Enum.GetValues(typeof(LogEventLevel)))
            {
                var levelName = level.ToString();
                config = config.WriteTo.Logger(lc =>
                    lc.Filter.ByIncludingOnly(e => e.Level == level)
                      .WriteTo.Async(a => a.File(
                          path: Path.Combine(filePath, $"{filePrefix}-{levelName}.log"),
                          rollingInterval: RollingInterval.Day,
                          retainedFileCountLimit: 10,
                          encoding: System.Text.Encoding.UTF8,
                          shared: true,
                          outputTemplate: template))
                );
            }

            // 控制台输出，跟全局配置一致
            if (consoleMinimumLevel != null)
            {
                config = config.WriteTo.Console(
                    restrictedToMinimumLevel: consoleMinimumLevel.Value,
                    outputTemplate: template);
            }

            // 忽略日志源，跟全局配置一致
            foreach (var source in ignoredSources)
            {
                config = config.MinimumLevel.Override(source, LogEventLevel.Warning);
            }

            return config.CreateLogger();
        }

        /// <summary>
        /// 创建独立的日志记录器（Microsoft.Extensions.Logging.ILogger&lt;T&gt; 类型），按级别分文件写入
        /// </summary>
        /// <typeparam name="T">日志类别类型</typeparam>
        /// <param name="filePrefix">文件名前缀，生成文件如 {prefix}-Information.log</param>
        /// <returns>Microsoft.Extensions.Logging.ILogger&lt;T&gt; 实例</returns>
        public static ILogger<T> Create<T>(string filePrefix)
        {
            var serilogLogger = Create(filePrefix);
            var factory = new SerilogLoggerFactory(serilogLogger);
            return factory.CreateLogger<T>();
        }
    }
}
