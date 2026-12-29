using System.Reflection;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyModel;
using Microsoft.Extensions.Hosting;

namespace WBC66.Autofac.Core
{
    /// <summary>
    /// 添加Autofac服务
    /// </summary>
    public static class AutofacSetup
    {
        /// <summary>
        /// 配置Autofac服务提供工厂和容器
        /// </summary>
        /// <param name="host">主机构建器</param>
        /// <param name="services">服务集合</param>
        /// <param name="customizeModule">自定义的模块</param>
        public static void AddAutofacHostSetup(this IHostBuilder host, IServiceCollection services, Action<ContainerBuilder> customizeModule = null)
        {
            if (host == null) { throw new ArgumentNullException(nameof(host)); }
            host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
            host.ConfigureContainer<ContainerBuilder>((context, builder) =>
            {
                //builder.Populate(services); // 将 IServiceCollection 中的服务填充到 Autofac 容器中
                builder.AddAutofacModule();
                // 自定义模块必须在批量注入之后
                customizeModule?.Invoke(builder);
            });
            services.AddRegisterDependencies();
            services.AddAutofac();
        }


        /// <summary>
        /// 批量注入 Service、Repository、Dao 结尾的类，按生命周期标记接口注册。
        /// 无标记接口时默认注册为 Scoped（InstancePerLifetimeScope）。
        /// </summary>
        /// <param name="builder">容器构建器</param>
        private static void AddAutofacModule(this ContainerBuilder builder)
        {
            var assemblies = GetAllAssemblies().ToArray();

            static bool IsCandidate(Type t) =>
                t.IsClass && !t.IsAbstract && t.IsPublic &&
                (t.Name.EndsWith("Repository", StringComparison.OrdinalIgnoreCase) ||
                 t.Name.EndsWith("Dao", StringComparison.OrdinalIgnoreCase) ||
                 t.Name.EndsWith("Service", StringComparison.OrdinalIgnoreCase));

            // Singleton — 有接口
            builder.RegisterAssemblyTypes(assemblies)
                .Where(t => IsCandidate(t) && typeof(ISingleton).IsAssignableFrom(t))
                .PublicOnly()
                .Where(t => t.GetInterfaces().Any())
                .SingleInstance()
                .AsImplementedInterfaces()
                .PreserveExistingDefaults();

            // Transient — 有接口
            builder.RegisterAssemblyTypes(assemblies)
                .Where(t => IsCandidate(t) && typeof(ITransient).IsAssignableFrom(t))
                .PublicOnly()
                .Where(t => t.GetInterfaces().Any())
                .InstancePerDependency()
                .AsImplementedInterfaces()
                .PreserveExistingDefaults();

            // Scoped / 无标记（默认）— 有接口
            builder.RegisterAssemblyTypes(assemblies)
                .Where(t => IsCandidate(t) && !typeof(ISingleton).IsAssignableFrom(t) && !typeof(ITransient).IsAssignableFrom(t))
                .PublicOnly()
                .Where(t => t.GetInterfaces().Any())
                .InstancePerLifetimeScope()
                .AsImplementedInterfaces()
                .PreserveExistingDefaults();

            // Singleton — 无接口
            builder.RegisterAssemblyTypes(assemblies)
                .Where(t => IsCandidate(t) && typeof(ISingleton).IsAssignableFrom(t))
                .PublicOnly()
                .Where(t => !t.GetInterfaces().Any())
                .SingleInstance()
                .PreserveExistingDefaults();

            // Scoped / 无标记（默认）— 无接口
            builder.RegisterAssemblyTypes(assemblies)
                .Where(t => IsCandidate(t) && !typeof(ISingleton).IsAssignableFrom(t) && !typeof(ITransient).IsAssignableFrom(t))
                .PublicOnly()
                .Where(t => !t.GetInterfaces().Any())
                .InstancePerLifetimeScope()
                .PreserveExistingDefaults();
        }

        /// <summary>
        /// 不使用autofac的将所有继承ITransient、ISingleton、IScoped接口的类注入到容器中
        /// </summary>
        /// <param name="services"></param>
        public static void AddServiceDynamic(this IServiceCollection services)
        {
            var assemblies = GetAllAssemblies();
            foreach (var assembly in assemblies)
            {
                var types = assembly.GetTypes().Where(t => t.IsClass);
                foreach (var type in types)
                {
                    if (typeof(ISingleton).IsAssignableFrom(type))
                    {
                        services.TryAddSingleton(type, type);
                    }
                    else if (typeof(ITransient).IsAssignableFrom(type))
                    {
                        services.TryAddTransient(type, type);
                    }
                    else if (typeof(IScoped).IsAssignableFrom(type))
                    {
                        services.TryAddScoped(type, type);
                    }
                }
            }
        }

        /// <summary>
        /// 不使用autofac的将所有继承ITransient、ISingleton、IScoped接口的类注入到容器中
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static void AddRegisterDependencies(this IServiceCollection services)
        {
            var assemblies = GetAllAssemblies();
            // 扫描三种生命周期的实现类
            var markerInterfaces = new[] { typeof(IScoped), typeof(ITransient), typeof(ISingleton) };
            foreach (var assembly in assemblies)
            {
                var types = assembly.GetTypes().Where(x => x.IsClass);
                var transientTypes = types
                    .Where(t => typeof(ITransient).IsAssignableFrom(t));

                var scopedTypes = types
                    .Where(t => typeof(IScoped).IsAssignableFrom(t));

                var singletonTypes = types
                    .Where(t => typeof(ISingleton).IsAssignableFrom(t));

                Register(services, transientTypes, markerInterfaces, ServiceLifetime.Transient);
                Register(services, scopedTypes, markerInterfaces, ServiceLifetime.Scoped);
                Register(services, singletonTypes, markerInterfaces, ServiceLifetime.Singleton);
            }
        }
        private static void Register(
            IServiceCollection services,
            IEnumerable<Type> types,
            Type[] markerInterfaces,
            ServiceLifetime lifetime)
        {
            foreach (var type in types)
            {
                // 该类真实的业务接口：排除生命周期标记接口
                var interfaces = type.GetInterfaces()
                    .Where(i => i != typeof(IDisposable))
                    .Where(i => !markerInterfaces.Contains(i))
                    .ToList();

                // 判断是否有符合 “I + 实现类名” 的接口
                var matchedInterface = interfaces
                    .FirstOrDefault(i => i.Name == $"I{type.Name}");

                if (matchedInterface != null)
                {
                    // 有匹配的接口 → 按接口注入
                    if (!services.Any(s => s.ServiceType == matchedInterface))
                    {
                        services.TryAdd(new ServiceDescriptor(matchedInterface, type, lifetime));
                        //Console.WriteLine($"Registered {matchedInterface.Name} → {type.Name} as {lifetime}");
                    }
                }
                else
                {
                    // 没有匹配接口 → 注册自身
                    if (!services.Any(s => s.ServiceType == type))
                    {
                        services.TryAdd(new ServiceDescriptor(type, type, lifetime));
                        //Console.WriteLine($"Registered {type.Name} as {lifetime}");
                    }
                }
            }
        }

        /// <summary>
        /// 获取应用自有程序集，排除框架和第三方包程序集，以加快启动速度并避免误匹配第三方类型。
        /// </summary>
        /// <returns></returns>
        private static List<Assembly> GetAllAssemblies()
        {
            // 跳过已知框架和基础设施程序集前缀
            static bool IsFrameworkAssembly(string name) =>
                name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("System.", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Autofac", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Serilog", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("NLog", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("SqlSugar", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("CSRedis", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Castle.", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Newtonsoft.", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Swashbuckle.", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("StackExchange.", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Yitter.", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "netstandard", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "mscorlib", StringComparison.OrdinalIgnoreCase);

            var assemblies = new List<Assembly>();
            var dependencies = DependencyContext.Default.RuntimeLibraries;
            foreach (var library in dependencies)
            {
                if (IsFrameworkAssembly(library.Name))
                    continue;
                try
                {
                    var assembly = Assembly.Load(new AssemblyName(library.Name));
                    assemblies.Add(assembly);
                }
                catch
                {
                    // 忽略加载失败的程序集
                }
            }
            return assemblies;
        }
    }
}