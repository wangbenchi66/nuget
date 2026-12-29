using Easy.Serilog.Core;
using Serilog;
using Serilog.Events;
using Serilog.Parsing;

namespace UnitTest
{
    [TestClass]
    public class SerilogExtensionsTest
    {
        [TestMethod]
        public void HealthCheckFilter_默认前缀_按路径边界过滤()
        {
            var filter = new HealthCheckFilter();

            Assert.IsFalse(filter.IsEnabled(CreateRequestEvent("/health")));
            Assert.IsFalse(filter.IsEnabled(CreateRequestEvent("/health/ready")));
            Assert.IsFalse(filter.IsEnabled(CreateRequestEvent("/healthz")));
            Assert.IsFalse(filter.IsEnabled(CreateRequestEvent("/HEALTH")));
            Assert.IsTrue(filter.IsEnabled(CreateRequestEvent("/healthcheck-report")));
            Assert.IsTrue(filter.IsEnabled(CreateRequestEvent("/healthy")));
            Assert.IsTrue(filter.IsEnabled(CreateRequestEvent("/api/users")));
        }

        [TestMethod]
        public void HealthCheckFilter_自定义前缀_去空白和尾部斜杠()
        {
            var filter = new HealthCheckFilter(new[] { " /ready ", "/live/", "", "  " });

            Assert.IsFalse(filter.IsEnabled(CreateRequestEvent("/ready")));
            Assert.IsFalse(filter.IsEnabled(CreateRequestEvent("/ready/status")));
            Assert.IsFalse(filter.IsEnabled(CreateRequestEvent("/live")));
            Assert.IsTrue(filter.IsEnabled(CreateRequestEvent("/readiness")));
        }

        [TestMethod]
        public void HealthCheckFilter_无RequestPath属性_不过滤()
        {
            var filter = new HealthCheckFilter();
            var template = new MessageTemplateParser().Parse("普通日志");
            var logEvent = new LogEvent(DateTimeOffset.Now, LogEventLevel.Information, null, template, Array.Empty<LogEventProperty>());

            Assert.IsTrue(filter.IsEnabled(logEvent));
        }

        [TestMethod]
        public void SerilogSetupOptions_ClearDefaults_重置全部内置与自定义值()
        {
            var options = new SerilogSetupOptions
            {
                FilePath = "logs",
                MinimumLevel = LogEventLevel.Error,
                ConsoleMinimumLevel = LogEventLevel.Warning,
                IgnoredSources = new[] { "Microsoft" },
                OutputTemplate = "template",
                RollingInterval = RollingInterval.Hour,
                RetainedFileCountLimit = 30,
                FileSizeLimitBytes = 1024,
                LevelOverrides = new Dictionary<string, LogEventLevel> { ["Microsoft"] = LogEventLevel.Error },
                FilterHealthCheck = true,
                HealthCheckPrefixes = new[] { "/ready" },
                ConfigureLogger = _ => { }
            };
            options.AppendIgnoredSources("System");
            options.AppendHealthCheckPrefixes("/live");

            options.ClearDefaults();

            Assert.IsNull(options.FilePath);
            Assert.AreEqual(SerilogDefaults.DefaultMinimumLevel, options.MinimumLevel);
            Assert.IsNull(options.ConsoleMinimumLevel);
            Assert.AreEqual(0, options.IgnoredSources!.Count());
            Assert.IsNull(options.OutputTemplate);
            Assert.IsFalse(options.EnableFileLogging);
            Assert.IsFalse(options.EnableLogContextEnrich);
            Assert.AreEqual(RollingInterval.Day, options.RollingInterval);
            Assert.IsNull(options.RetainedFileCountLimit);
            Assert.IsNull(options.FileSizeLimitBytes);
            Assert.IsNull(options.LevelOverrides);
            Assert.IsFalse(options.FilterHealthCheck);
            Assert.IsNull(options.HealthCheckPrefixes);
            Assert.IsNull(options.ConfigureLogger);
            Assert.AreEqual(0, options.AppendedIgnoredSources.Count);
            Assert.AreEqual(0, options.AppendedHealthCheckPrefixes.Count);
        }

        [TestMethod]
        public void SerilogSetupOptions_追加方法_叠加并过滤空值()
        {
            var options = new SerilogSetupOptions();

            options.AppendIgnoredSources("System.Net.Http", " ", "Microsoft");
            options.AppendIgnoredSources("Microsoft");
            options.AppendHealthCheckPrefixes("/ready", "", "/live");

            CollectionAssert.AreEqual(new[] { "System.Net.Http", "Microsoft", "Microsoft" }, options.AppendedIgnoredSources.ToArray());
            CollectionAssert.AreEqual(new[] { "/ready", "/live" }, options.AppendedHealthCheckPrefixes.ToArray());
        }

        [TestMethod]
        public void SerilogSetupOptions_级别覆盖_可叠加且同名覆盖()
        {
            var options = new SerilogSetupOptions();

            options.AddLevelOverride("Microsoft", LogEventLevel.Warning);
            options.AddLevelOverride("System.Net.Http", LogEventLevel.Error);
            options.AddLevelOverride("Microsoft", LogEventLevel.Fatal);
            options.AppendLevelOverrides(new Dictionary<string, LogEventLevel>
            {
                ["System"] = LogEventLevel.Warning,
                ["System.Net.Http"] = LogEventLevel.Information
            });

            Assert.AreEqual(3, options.LevelOverrides!.Count);
            Assert.AreEqual(LogEventLevel.Fatal, options.LevelOverrides["Microsoft"]);
            Assert.AreEqual(LogEventLevel.Information, options.LevelOverrides["System.Net.Http"]);
            Assert.AreEqual(LogEventLevel.Warning, options.LevelOverrides["System"]);
        }

        [TestMethod]
        public void SerilogSetupOptions_AddLevelOverride_空源抛出异常()
        {
            var options = new SerilogSetupOptions();

            Assert.ThrowsException<ArgumentException>(() => options.AddLevelOverride(" ", LogEventLevel.Warning));
        }

        private static LogEvent CreateRequestEvent(string path)
        {
            var template = new MessageTemplateParser().Parse("HTTP {RequestPath}");
            var properties = new[]
            {
                new LogEventProperty("RequestPath", new ScalarValue(path))
            };
            return new LogEvent(DateTimeOffset.Now, LogEventLevel.Information, null, template, properties);
        }
    }
}
