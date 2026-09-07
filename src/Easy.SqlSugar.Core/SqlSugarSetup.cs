using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SqlSugar;

namespace Easy.SqlSugar.Core
{
    /// <summary>
    /// sqlsugar服务
    /// </summary>
    public static class SqlSugarSetup
    {

        /// <summary>
        /// SqlSugar服务 Singleton单例
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configs"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public static void AddSqlSugarSingletonSetup(this IServiceCollection services, SqlSugarScope configs)
        {
            if (services == null) { throw new ArgumentNullException(nameof(services)); }
            if (configs == null)
                throw new ArgumentNullException("请检查是否配置数据库连接字符串");
            //配置文件加工
            configs = ConfigProcessing(configs);
            services.AddSingleton<ISqlSugarClient>(s =>
            {
                return configs;
            });
            AddService(services, 1);
        }

        /// <summary>
        /// SqlSugar服务 Singleton单例
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configs"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public static void AddSqlSugarSingletonSetup(this IServiceCollection services, SqlSugarClient configs)
        {
            if (services == null) { throw new ArgumentNullException(nameof(services)); }
            if (configs == null)
                throw new ArgumentNullException("请检查是否配置数据库连接字符串");
            //配置文件加工
            configs = ConfigProcessing(configs);
            services.AddSingleton<ISqlSugarClient>(s =>
            {
                return configs;
            });
            AddService(services, 1);
        }

        /// <summary>
        /// SqlSugar服务 Scoped作用域(首选)
        /// 所有依赖BaseSqlSugarRepository的类会自动注入
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configs"></param>
        /// <exception cref="ArgumentNullException"></exception>
        public static void AddSqlSugarScopedSetup(this IServiceCollection services, SqlSugarScope configs)
        {
            if (services == null) { throw new ArgumentNullException(nameof(services)); }
            if (configs == null)
                throw new ArgumentNullException("请检查是否配置数据库连接字符串");
            //配置文件加工
            configs = ConfigProcessing(configs);
            services.AddScoped<ISqlSugarClient>(s =>
            {
                return configs;
            });
            AddService(services, 2);
        }

        /// <summary>
        /// SqlSugar服务 Scoped作用域
        /// 所有依赖BaseSqlSugarRepository的类会自动注入
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configs"></param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <returns></returns>
        public static void AddSqlSugarScopedSetup(this IServiceCollection services, SqlSugarClient configs)
        {
            if (services == null) { throw new ArgumentNullException(nameof(services)); }
            if (configs == null)
                throw new ArgumentNullException("请检查是否配置数据库连接字符串");
            //配置文件加工
            configs = ConfigProcessing(configs);
            services.AddScoped<ISqlSugarClient>(s =>
            {
                return configs;
            });
            AddService(services, 2);
        }

        private static SqlSugarScope ConfigProcessing(SqlSugarScope configs)
        {
            //用反射获取_configs，单个的获取补到多库
            var field = typeof(SqlSugarScope).GetField("_configs", BindingFlags.NonPublic | BindingFlags.Instance);
            var _configs = field.GetValue(configs) as List<ConnectionConfig>;
            ConfigProcessing(_configs);
            return configs;
        }

        private static SqlSugarClient ConfigProcessing(SqlSugarClient configs)
        {
            //用反射获取_configs，单个的获取补到多库
            var field = typeof(SqlSugarClient).GetField("_configs", BindingFlags.NonPublic | BindingFlags.Instance);
            var _configs = field.GetValue(configs) as List<ConnectionConfig>;
            ConfigProcessing(_configs);
            return configs;
        }

        /// <summary>
        /// 配置加工
        /// </summary>
        /// <param name="configs"></param>
        private static void ConfigProcessing(List<ConnectionConfig> configs)
        {
            foreach (var item in configs)
            {
                //item.ConfigureExternalServices ??= UniversalExtensions.InitConfigureExternalServices();
                item.ConfigureExternalServices ??= new ConfigureExternalServices();
                //如果外部服务没有配置，则使用默认的表达式树解析服务和实体服务
                if (item.ConfigureExternalServices.EntityService == null)
                    item.ConfigureExternalServices.EntityService = UniversalExtensions.InitEntityService;
                if (item.ConfigureExternalServices.EntityNameService == null)
                    item.ConfigureExternalServices.EntityNameService = UniversalExtensions.InitEntityNameService;

                //初始化扩展方法
                //item.ConfigureExternalServices.SqlFuncServices ??= new List<SqlFuncExternal>();
                //item.ConfigureExternalServices.SqlFuncServices.AddRange(UniversalExtensions.InitSqlFuncExternals());
            }
        }

        /// <summary>
        /// 服务注入
        /// </summary>
        /// <param name="services"></param>
        /// <param name="lifecycleType">1:Singleton 2:Scoped</param>
        /// <exception cref="ArgumentNullException"></exception>
        /// <remarks>默认Singleton</remarks>
        /// <returns></returns>
        private static void AddService(IServiceCollection services, int lifecycleType = 1)
        {
            services.AddHttpContextAccessor();
            SqlSugarAppService.Services = services;
            //StartSelfCheck();
            var bseSqlSugarRepositorytypes = GetAssemblyList();
            if (lifecycleType == 1)
            {
                foreach (var type in bseSqlSugarRepositorytypes)
                {
                    services.TryAddSingleton(type);
                }
                services.AddSingleton(typeof(IBaseSqlSugarRepository<>), typeof(BaseSqlSugarRepository<>));
                services.AddSingleton(typeof(BaseSqlSugarRepository<>));
                services.AddSingleton(typeof(IBaseSqlSugarService<>), typeof(BaseSqlSugarService<>));
                services.AddSingleton(typeof(BaseSqlSugarService<>));
            }
            else if (lifecycleType == 2)
            {
                foreach (var type in bseSqlSugarRepositorytypes)
                {
                    services.TryAddScoped(type);
                }
                services.AddScoped(typeof(IBaseSqlSugarRepository<>), typeof(BaseSqlSugarRepository<>));
                services.AddScoped(typeof(BaseSqlSugarRepository<>));
                services.AddScoped(typeof(IBaseSqlSugarService<>), typeof(BaseSqlSugarService<>));
                services.AddScoped(typeof(BaseSqlSugarService<>));
            }
            //雪花id设置,雪花id必须是0-31之内
            SnowFlakeSingle.WorkId = UniversalExtensions.GetRandomWorkId();

        }

        private static IEnumerable<Type> GetAssemblyList(string name = "BaseSqlSugarRepository")
        {
            var assembly = Assembly.GetEntryAssembly();
            return assembly.GetTypes().Where(t => t.BaseType != null && t.BaseType.Name == name);
        }

        /// <summary>
        /// 在 app.Build() 之后调用，将 ASP.NET Core 真实的 IServiceProvider 注入，
        /// 确保 IHttpContextAccessor 能正确感知当前 HTTP 请求上下文。
        /// <para>
        /// 未调用此方法时，IHttpContextAccessor 级别不生效，自动降级为静态 IServiceProvider 兜底。
        /// </para>
        /// <example>
        /// var app = builder.Build();
        /// app.Services.UseSqlSugarSetup();
        /// </example>
        /// </summary>
        public static IServiceProvider UseSqlSugarSetup(this IServiceProvider serviceProvider)
        {
            SqlSugarAppService.ServicesProvider = serviceProvider;
            return serviceProvider;
        }

        /// <summary>
        /// 启动自检 检查数据库状态是否有异常
        /// </summary>
        private static void StartSelfCheck()
        {
            //遍历所有数据库是否正常
            var connectionConfigs = SugarDbManger.GetConnectionConfigs();
            foreach (var db in connectionConfigs)
            {
                try
                {
                    var dbClient = SugarDbManger.GetConfigDb(db.ConfigId.ToString());
                    dbClient.Ado.Connection.Open();
                    dbClient.Ado.Connection.Close();
                    //System.Console.WriteLine($"数据库连接正常，ConfigId：{db.ConfigId}");
                }
                catch (Exception ex)
                {
                    System.Console.WriteLine($"数据库连接异常，ConfigId：{db.ConfigId}，异常信息：{ex.Message + ex.InnerException}");
                }
            }
        }
    }
}