using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// 简易日志工厂，复用 AddSerilogHost 的全局配置，按文件名前缀创建独立 Logger
    /// <para>相同前缀的 Logger 会被缓存复用，避免重复创建文件句柄</para>
    /// </summary>
    public static class EasyLogger
    {
        #region Logger 缓存

        /// <summary>
        /// Serilog.ILogger 实例缓存（按文件名前缀）
        /// </summary>
        private static readonly ConcurrentDictionary<string, global::Serilog.ILogger> _loggerCache = new();

        /// <summary>
        /// SerilogLoggerFactory 实例缓存（按文件名前缀，用于 ILogger&lt;T&gt; 的创建）
        /// </summary>
        private static readonly ConcurrentDictionary<string, SerilogLoggerFactory> _factoryCache = new();

        #endregion Logger 缓存

        #region 创建 Serilog.ILogger

        /// <summary>
        /// 创建独立的 Serilog 日志记录器，按级别分文件写入
        /// <para>相同前缀复用同一个 Logger 实例，避免重复创建文件句柄</para>
        /// </summary>
        /// <param name="filePrefix">文件名前缀，生成文件如 {prefix}-Information.log</param>
        /// <returns>Serilog.ILogger 实例</returns>
        /// <exception cref="InvalidOperationException">未调用 AddSerilogHost 初始化时抛出</exception>
        /// <exception cref="ArgumentException">文件名前缀为空时抛出</exception>
        public static global::Serilog.ILogger Create(string filePrefix)
        {
            if (!SerilogDefaults.IsInitialized)
                throw new InvalidOperationException("请先调用 AddSerilogHost 初始化日志配置后再使用 EasyLogger.Create");

            if (string.IsNullOrWhiteSpace(filePrefix))
                throw new ArgumentException("文件名前缀不能为空", nameof(filePrefix));

            return _loggerCache.GetOrAdd(filePrefix, prefix => CreateInternal(prefix));
        }

        #endregion 创建 Serilog.ILogger

        #region 创建 ILogger<T>

        /// <summary>
        /// 创建独立的 Microsoft.Extensions.Logging.ILogger&lt;T&gt; 日志记录器，按级别分文件写入
        /// <para>相同前缀复用同一个底层 Logger 和 LoggerFactory，避免重复创建</para>
        /// </summary>
        /// <typeparam name="T">日志类别类型</typeparam>
        /// <param name="filePrefix">文件名前缀，生成文件如 {prefix}-Information.log</param>
        /// <returns>Microsoft.Extensions.Logging.ILogger&lt;T&gt; 实例</returns>
        /// <exception cref="InvalidOperationException">未调用 AddSerilogHost 初始化时抛出</exception>
        /// <exception cref="ArgumentException">文件名前缀为空时抛出</exception>
        public static ILogger<T> Create<T>(string filePrefix)
        {
            if (!SerilogDefaults.IsInitialized)
                throw new InvalidOperationException("请先调用 AddSerilogHost 初始化日志配置后再使用 EasyLogger.Create<T>");

            if (string.IsNullOrWhiteSpace(filePrefix))
                throw new ArgumentException("文件名前缀不能为空", nameof(filePrefix));

            var factory = _factoryCache.GetOrAdd(filePrefix, prefix =>
            {
                var serilogLogger = _loggerCache.GetOrAdd(prefix, p => CreateInternal(p));
                return new SerilogLoggerFactory(serilogLogger);
            });

            return factory.CreateLogger<T>();
        }

        #endregion 创建 ILogger<T>

        #region 缓存管理

        /// <summary>
        /// 清空 Logger 与 LoggerFactory 缓存，配置变更后由 SerilogDefaults.SetRuntimeConfig 调用
        /// </summary>
        internal static void ResetCache()
        {
            _loggerCache.Clear();
            _factoryCache.Clear();
        }

        #endregion 缓存管理

        #region 内部实现

        /// <summary>
        /// 创建 Serilog Logger 实例（内部方法，不走缓存）
        /// </summary>
        /// <param name="filePrefix">文件名前缀</param>
        /// <returns>Serilog.ILogger 实例</returns>
        private static global::Serilog.ILogger CreateInternal(string filePrefix)
        {
            var runtimeConfig = SerilogDefaults.RuntimeConfig;
            var template = runtimeConfig.OutputTemplate;

            var config = new LoggerConfiguration();
            if (runtimeConfig.EnableLogContextEnrich)
            {
                config = config.Enrich.FromLogContext();
            }
            config = config.MinimumLevel.Is(runtimeConfig.MinimumLevel);

            if (runtimeConfig.EnableFileLogging)
            {
                config = config.ConfigureFileByLevel(runtimeConfig.FilePath, template, filePrefix,
                    rollingInterval: runtimeConfig.RollingInterval,
                    retainedFileCountLimit: runtimeConfig.RetainedFileCountLimit,
                    fileSizeLimitBytes: runtimeConfig.FileSizeLimitBytes,
                    filterHealthCheck: runtimeConfig.FilterHealthCheck,
                    healthCheckPrefixes: runtimeConfig.HealthCheckPrefixes);
            }

            // 控制台输出，跟全局配置一致
            if (runtimeConfig.ConsoleMinimumLevel != null)
            {
                config = config.WriteTo.Console(
                    restrictedToMinimumLevel: runtimeConfig.ConsoleMinimumLevel.Value,
                    outputTemplate: template);
            }

            // 忽略日志源，跟全局配置一致
            foreach (var source in runtimeConfig.IgnoredSources)
            {
                config = config.MinimumLevel.Override(source, LogEventLevel.Warning);
            }

            // 按命名空间覆盖级别，跟全局配置一致
            if (runtimeConfig.LevelOverrides != null)
            {
                foreach (var item in runtimeConfig.LevelOverrides)
                {
                    config = config.MinimumLevel.Override(item.Key, item.Value);
                }
            }

            return config.CreateLogger();
        }

        #endregion 内部实现
    }
}
