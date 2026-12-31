Status: ready-for-agent

# NuGet 包套件核心优化规格说明

## Problem Statement

`Easy.SqlSugar.Core`、`Easy.Cache.Core`、`WBC66.Autofac.Core` 三个核心包存在若干影响生产稳定性、性能和可维护性的问题：

- `Easy.SqlSugar.Core` 的仓储基类在构造注入缺失时会调用 `BuildServiceProvider()` 构建第二个 DI 容器，导致 Scoped 服务生命周期变为 Singleton，造成跨请求数据串用和内存泄漏；`SqlPageQuery` 先全量拉取数据到内存再分页，大数据量下性能不可接受；SqlSugar AOP 和事务异常处理均使用 `Console.WriteLine` 输出，日志无法被结构化日志框架聚合。
- `Easy.Cache.Core` 的 `GetOrAddAsync` 无并发锁保护，高并发下产生缓存击穿；`GetCacheKeys` 通过反射访问 `IMemoryCache` 私有字段，.NET 版本升级时会静默崩溃；`HSetRemove` 方法存在于 Redis 实现中但不在 `IEasyCacheService` 接口里，破坏了依赖抽象的设计原则。
- `WBC66.Autofac.Core` 将所有 Service 强制注册为 Singleton，当 Service 依赖 Scoped 仓储时产生 Captive Dependency 问题（Scoped 实例被 Singleton 长期持有，跨请求不释放）。

## Solution

对三个包按优先级进行针对性修复：P0 问题（生产安全风险）优先修复，P1 问题（升级炸弹/性能陷阱）次之，P2 问题（接口完整性/日志）随后。核心原则：不引入破坏性 API 变更，保持向后兼容。

## User Stories

### Easy.SqlSugar.Core — 仓储层

1. 作为包使用者，我希望仓储类在 DI 容器正确配置时直接通过构造注入获取 `ISqlSugarClient`，而不依赖全局静态兜底，从而避免 Scoped 生命周期被错误提升为 Singleton。
2. 作为包使用者，我希望当构造注入未提供 `ISqlSugarClient` 时，框架抛出明确的异常，提示配置错误，而不是静默降级到不安全的服务定位器。
3. 作为包使用者，我希望 `SqlPageQuery`/`SqlPageQueryAsync` 在数据库层面执行分页（通过 `ROW_NUMBER` / `LIMIT OFFSET`），而不是全量拉取后在内存截断。
4. 作为包使用者，我希望 SqlSugar AOP（`OnLogExecuting`/`OnLogExecuted`/`OnError`）的日志输出可以接入 `ILogger`，而不是固定写到控制台。
5. 作为包使用者，我希望事务方法（`DbContextBeginTransaction`/`DbContextBeginTransactionAsync`）的异常日志通过 `ILogger` 或传入的委托输出，而不是 `Console.WriteLine`。
6. 作为包使用者，我希望 SqlSugar AOP 使用 `UtilMethods.GetNativeSql()` 官方 API 拼接完整 SQL，而不是手动字符串替换参数。
7. 作为包维护者，我希望 `GetSugarParameters` 死代码、大段注释掉的 `InsertOrUpdate` 重载和 Singleton lifecycle 遗留分支被清理，降低维护负担。

### Easy.Cache.Core — 缓存层

8. 作为包使用者，我希望 `GetOrAddAsync`（内存缓存和 Redis 两个实现）在并发访问时只触发一次回源调用，防止缓存击穿（Cache Stampede）。
9. 作为包使用者，我希望 `GetCacheKeys` / `SearchKeys` 在内存缓存实现中不依赖反射读取私有字段，以保证 .NET 版本升级后的稳定性。
10. 作为包使用者，我希望 `HSetRemove`/`HSetRemoveAsync` 被添加到 `IEasyCacheService` 接口，从而可以通过抽象层调用 Hash 字段删除功能。
11. 作为包使用者，我希望内存缓存实现中 `BatchHSet` 抛出的是 `NotSupportedException`（与其他不支持的分布式操作保持一致），而不是 `NotImplementedException`。
12. 作为包使用者，我希望内存缓存的 `HSetRemove`/`HSetRemoveAsync` 抛出 `NotSupportedException`，并附带中文说明。

### WBC66.Autofac.Core — 依赖注入层

13. 作为包使用者，我希望 Autofac 自动扫描时遵循类实现的生命周期标记接口（`ITransient`/`ISingleton`/`IScoped`），而不是按命名约定强制注册为 Singleton。
14. 作为包使用者，我希望 `HasLifetimeInterface` 死代码被移除或被实际调用，保持代码库整洁。
15. 作为包维护者，我希望 `GetAllAssemblies` 的扫描范围被限定为应用自有程序集（入口程序集 + 显式白名单），而不是加载全部运行时库，以加快启动速度并避免误匹配第三方类型。

## Implementation Decisions

### Easy.SqlSugar.Core

- **移除静态 DI 兜底**：`BaseSqlSugarRepository` 的 `GetSqlSugarClient()` 方法移除第二级（`IHttpContextAccessor`）和第三级（`SqlSugarAppService.ServicesProvider`）降级路径。若构造注入未提供 `ISqlSugarClient`，抛出 `InvalidOperationException`，消息用中文说明正确的注册方式。`SqlSugarAppService.Services.BuildServiceProvider()` 的懒加载路径一并删除。
- **SqlPageQuery 改为 DB 层分页**：`SqlPageQuery`/`SqlPageQueryAsync` 通过 SqlSugar 的 `ToPageList`（原生分页 API）替代 `SqlQuery` + `.Skip().Take()`。
- **日志改为 ILogger**：`SqlSugarAop` 构造函数接受可选的 `ILogger` 参数（或 `Action<string>` 委托），`Console.WriteLine` 调用替换为 `logger?.LogDebug/LogError`；`DbContextBeginTransaction` 异常块中 `Console.WriteLine` 删除，依赖已有的 `logAction` 委托。
- **SQL 拼接改用官方 API**：`GetWholeSql` 方法改用 `UtilMethods.GetNativeSql(sql, paramArr)`。
- **清理死代码**：删除 `GetSugarParameters` 私有方法、注释掉的 `InsertOrUpdate` 重载、Singleton lifecycle 遗留分支。

### Easy.Cache.Core

- **GetOrAddAsync 防击穿**：内存缓存实现改用 `IMemoryCache.GetOrCreateAsync`（框架内置防穿透）；Redis 实现在回源调用前通过已有的 `Lock` 方法加分布式锁，拿到锁后再次检查缓存命中，未命中才回源。
- **GetCacheKeys 去反射**：`EasyMemoryCacheService` 内部用 `ConcurrentDictionary<string, byte>` 自行维护键集合，`Add`/`AddAsync`/`Remove`/`RemoveAsync` 时同步维护；`SearchKeys` 改为查询该字典并支持前缀/通配符过滤。
- **HSetRemove 加入接口**：`IEasyCacheService` 新增 `HSetRemove(string key, string field)` 和 `HSetRemoveAsync(string key, string field)` 两个方法；`EasyMemoryCacheService` 实现抛 `NotSupportedException`，`EasyRedisCacheService` 已有实现，补充接口签名即可。
- **BatchHSet 异常类型统一**：`EasyMemoryCacheService.BatchHSet` 改为抛 `NotSupportedException`。

### WBC66.Autofac.Core

- **生命周期标记接口生效**：`AddAutofacModule` 中的注册逻辑优先检查 `HasLifetimeInterface`（`ITransient`/`ISingleton`/`IScoped`），按接口对应的 Autofac 生命周期注册；未实现任何标记接口的类按原命名约定默认注册为 Scoped（而非 Singleton）。
- **`HasLifetimeInterface` 复用**：现有死代码 `HasLifetimeInterface` 方法接入主注册逻辑，不再重复实现。
- **程序集扫描收窄**：`GetAllAssemblies` 改为仅扫描 `Assembly.GetEntryAssembly()` 及其直接引用的非框架程序集（排除 `Microsoft.*`、`System.*`、`Autofac.*` 等），不再遍历 `DependencyContext.Default.RuntimeLibraries` 全量。

## Testing Decisions

- **好的测试关注外部行为**：测试通过接口（`IEasyCacheService`、`IBaseSqlSugarRepository<T>`）而不是具体实现类；不测试反射细节或内部数据结构；测试描述业务行为而非实现步骤。
- **需要测试的模块**：
  - `Easy.Cache.Core`：`GetOrAddAsync` 并发安全性（多线程同时调用，回源委托只执行一次）；`SearchKeys` 正确性；`HSetRemove` 在 Redis 实现中的功能，在内存实现中的 `NotSupportedException`。
  - `Easy.SqlSugar.Core`：`SqlPageQuery` 在模拟数据库下的分页 SQL 正确性；构造注入缺失时的明确异常。
  - `WBC66.Autofac.Core`：实现了 `IScoped` 的 Service 被注册为 Scoped、实现了 `ISingleton` 的注册为 Singleton。
- **先例**：`test/UnitTest/RedisTest.cs` 是缓存测试的现有参考；`BaseUnitTest` 基类提供 DI 容器配置，新测试应继承此基类。

## Out of Scope

- `ConfigProcessing` 反射 SqlSugar 私有字段 `_configs`：改动需要深入了解 SqlSugar 内部 API，风险较高，留待后续专项处理。
- SqlSugar AOP 接入 AOP 拦截器（`EnableInterfaceInterceptors`）：功能扩展，不在本次修复范围内。
- `GetAllAssemblies` 支持多类库场景的文档补充：文档工作独立处理。
- WebApi.Test 包依赖版本升级：测试项目，不影响生产包质量。
- 三套 API 文档 UI（Scalar + Swashbuckle + Knife4j）整合：测试项目问题，不在本次范围内。

## Further Notes

- 所有变更保持向后兼容，不修改公开接口签名（`HSetRemove` 加入接口是新增，不是破坏性变更）。
- `IEasyCacheService.HSetRemove` 新增后，所有实现类必须同步添加，包括任何用户自定义的 `IEasyCacheService` 实现——这是唯一可能影响使用者的变更点，发版时需在 CHANGELOG 中注明。
- 本次优化不涉及 API 外观（方法名、参数列表）变更，升级无需修改调用方代码。
