using Easy.Serilog.Core;
using Serilog;

namespace WebApi.Test.Apis
{
    public class SerilogApis : BaseApi
    {
        private readonly ILogger<SerilogApis> _logger;

        //创建一个单独的日志记录器 把日志放在指定的位置
        private readonly Serilog.ILogger _fileLogger;
        private readonly ILogger<SerilogApis> _fileLogger2;
        public SerilogApis(ILogger<SerilogApis> logger)
        {
            _logger = logger;
            _fileLogger = EasyLogger.Create("FileLoggerTest");
            _fileLogger2 = EasyLogger.Create<SerilogApis>("FileLoggerTest2");
        }

        public object Get()
        {
            _logger.LogInformation("当前时间{date}", DateTime.Now.ToString("G"));
            _logger.LogWarning("当前时间{date}", DateTime.Now);
            _logger.LogError("当前时间{date}", DateTime.Now);
            _logger.LogCritical("当前时间{date}", DateTime.Now);
            _logger.LogDebug("当前时间{date}", DateTime.Now);
            _logger.LogTrace("当前时间{date}", DateTime.Now);
            return "ok";
        }
        public object SerilogTest()
        {
            Log.Verbose("这是一个 Verbose 级别的日志");
            Log.Debug("这是一个 Debug 级别的日志");
            Log.Information("这是一个 Information 级别的日志");
            Log.Warning("这是一个 Warning 级别的日志");
            Log.Error("这是一个 Error 级别的日志");
            Log.Fatal("这是一个 Fatal 级别的日志");
            return "Serilog test completed";
        }


        //测试单独的日志记录器（Serilog.ILogger）
        public object FileLoggerTest()
        {
            _fileLogger.Information("这是一个单独日志记录器的 Information 级别的日志");
            _fileLogger.Warning("这是一个单独日志记录器的 Warning 级别的日志");
            _fileLogger.Error("这是一个单独日志记录器的 Error 级别的日志");
            return "File logger test completed";
        }

        //测试单独的日志记录器（ILogger<T>）
        public object FileLoggerTest2()
        {
            _fileLogger2.LogInformation("这是一个ILogger<T>单独日志记录器的 Information 级别的日志");
            _fileLogger2.LogWarning("这是一个ILogger<T>单独日志记录器的 Warning 级别的日志");
            _fileLogger2.LogError("这是一个ILogger<T>单独日志记录器的 Error 级别的日志");
            return "File logger2 test completed";
        }
    }
}