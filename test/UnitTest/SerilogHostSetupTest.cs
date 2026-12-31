using System.Net;
using Easy.Serilog.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace UnitTest
{
    /// <summary>
    /// Serilog 宿主初始化与运行期行为测试（覆盖 net6.0 / net8.0 / net10.0 三个目标框架）
    /// </summary>
    [TestClass]
    public class SerilogHostSetupTest
    {
        /// <summary>
        /// 创建临时日志目录
        /// </summary>
        /// <returns>临时目录绝对路径</returns>
        private static string CreateTempDir()
        {
            var path = Path.Combine(Path.GetTempPath(), "EasySerilogTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>
        /// 清理临时日志目录（文件可能仍被占用，忽略清理异常）
        /// </summary>
        /// <param name="path">临时目录绝对路径</param>
        private static void TryDeleteDir(string path)
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }
            catch
            {
                // 忽略清理异常，不影响测试结果
            }
        }

        /// <summary>
        /// 在目录中查找按天滚动的日志文件（文件名形如 {前缀}{日期}.log）
        /// </summary>
        /// <param name="directory">日志目录</param>
        /// <param name="prefix">文件名前缀，如 Information、audit-Information</param>
        /// <returns>找到的日志文件路径</returns>
        private static string FindLogFile(string directory, string prefix)
        {
            var files = Directory.GetFiles(directory, prefix + "*.log");
            Assert.IsTrue(files.Length > 0, $"未在 {directory} 中生成 {prefix}*.log 日志文件");
            return files[0];
        }

        /// <summary>
        /// 验证委托配置初始化成功，主日志与 EasyLogger 独立日志都能写入文件
        /// </summary>
        [TestMethod]
        public void DelegateConfig_WritesMainAndEasyLoggerFiles()
        {
            var tempPath = CreateTempDir();
            try
            {
                var builder = WebApplication.CreateBuilder();
                builder.Host.AddSerilogHost(options =>
                {
                    options.FilePath = tempPath;
                    options.MinimumLevel = LogEventLevel.Information;
                    options.ConsoleMinimumLevel = null;
                });

                using var app = builder.Build();

                Log.Information("主日志测试消息");
                var easyLogger = EasyLogger.Create("audit");
                easyLogger.Information("独立日志测试消息");
                // 释放独立日志记录器，触发异步文件 Sink 刷新
                (easyLogger as IDisposable)?.Dispose();
                Log.CloseAndFlush();

                // 按天滚动会在文件名后追加日期，例如 Information20261231.log
                var infoFile = FindLogFile(tempPath, "Information");
                var auditFile = FindLogFile(tempPath, "audit-Information");
                StringAssert.Contains(File.ReadAllText(infoFile), "主日志测试消息");
                StringAssert.Contains(File.ReadAllText(auditFile), "独立日志测试消息");
            }
            finally
            {
                TryDeleteDir(tempPath);
            }
        }

        /// <summary>
        /// 验证 UseSerilogSetup 请求日志中间件正常工作，并能记录请求日志到文件
        /// </summary>
        [TestMethod]
        public async Task UseSerilogSetup_RequestLoggingMiddleware_RecordsRequestLog()
        {
            var tempPath = CreateTempDir();
            try
            {
                var builder = WebApplication.CreateBuilder();
                builder.WebHost.UseUrls("http://127.0.0.1:0");
                builder.Host.AddSerilogHost(options =>
                {
                    options.FilePath = tempPath;
                    options.MinimumLevel = LogEventLevel.Information;
                    options.ConsoleMinimumLevel = null;
                    // 默认忽略源会将请求日志中间件降为 Warning，这里清空以便验证请求日志输出
                    options.IgnoredSources = Array.Empty<string>();
                });

                using var app = builder.Build();
                app.UseSerilogSetup();
                app.MapGet("/ping", () => "pong");

                await app.StartAsync();
                try
                {
                    var address = app.Urls.First();
                    using var client = new HttpClient();
                    var response = await client.GetAsync($"{address}/ping");
                    Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                    Assert.AreEqual("pong", await response.Content.ReadAsStringAsync());
                }
                finally
                {
                    await app.StopAsync();
                }

                Log.CloseAndFlush();

                var infoFile = FindLogFile(tempPath, "Information");
                var content = File.ReadAllText(infoFile);
                StringAssert.Contains(content, "HTTP GET /ping");
                StringAssert.Contains(content, "状态码 200");
            }
            finally
            {
                TryDeleteDir(tempPath);
            }
        }
    }
}
