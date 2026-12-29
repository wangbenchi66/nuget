using Serilog.Core;
using Serilog.Events;

namespace Easy.Serilog.Core
{
    /// <summary>
    /// 健康检查请求日志过滤器，前缀匹配 /health 和 /healthz 路径
    /// <para>匹配示例：/health、/healthz、/health/status、/health/ready 等</para>
    /// </summary>
    public class HealthCheckFilter : ILogEventFilter
    {
        /// <summary>
        /// 默认健康检查路径前缀列表
        /// </summary>
        internal static readonly string[] DefaultHealthCheckPrefixes = { "/health", "/healthz" };

        /// <summary>
        /// 当前实例使用的健康检查路径前缀列表
        /// </summary>
        private readonly string[] _healthCheckPrefixes;

        /// <summary>
        /// 创建健康检查请求日志过滤器
        /// </summary>
        /// <param name="healthCheckPrefixes">自定义健康检查路径前缀，为 null 或空时使用默认前缀 /health、/healthz</param>
        public HealthCheckFilter(IEnumerable<string>? healthCheckPrefixes = null)
        {
            _healthCheckPrefixes = healthCheckPrefixes?
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim().TrimEnd('/'))
                .Where(p => p.Length > 0)
                .ToArray() ?? Array.Empty<string>();
            if (_healthCheckPrefixes.Length == 0)
                _healthCheckPrefixes = DefaultHealthCheckPrefixes;
        }

        /// <summary>
        /// 判断日志事件是否应该被记录
        /// </summary>
        /// <param name="logEvent">日志事件</param>
        /// <returns>true 表示记录，false 表示过滤掉</returns>
        public bool IsEnabled(LogEvent logEvent)
        {
            if (!logEvent.Properties.TryGetValue("RequestPath", out var requestPath))
                return true;

            var pathValue = requestPath.ToString().Trim('"');
            foreach (var prefix in _healthCheckPrefixes)
            {
                // 精确匹配前缀本身，或前缀后紧跟 "/" 才算命中，避免误伤 /healthcheck-report 这类路径
                if (pathValue.Equals(prefix, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (pathValue.Length > prefix.Length
                    && pathValue.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && pathValue[prefix.Length] == '/')
                    return false;
            }

            return true;
        }
    }
}
