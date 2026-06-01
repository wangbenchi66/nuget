# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 项目概述

这是一个 .NET NuGet 包集合，包含 11 个独立功能库，面向企业级 ASP.NET Core 应用开发。包发布到私有 NuGet 源（BaGet）和官方 NuGet.org。

## 常用命令

### 构建与测试
```bash
# 构建整个解决方案
dotnet build Nuget.sln

# 运行单元测试
dotnet test test/UnitTest/UnitTest.csproj

# 运行单个测试方法
dotnet test test/UnitTest/UnitTest.csproj --filter "FullyQualifiedName~RedisTest"

# 启动 Web API 测试项目
dotnet run --project test/WebApi.Test/WebApi.Test.csproj
```

### 打包与发布
构建时自动生成 .nupkg 文件（`<GeneratePackageOnBuild>True</GeneratePackageOnBuild>`），输出到项目根目录下 bin 文件夹。

```bash
# 发布到私有 BaGet 源
nuget push *.nupkg -Source http://k8s.baget.com/v3/index.json

# 发布到官方 NuGet
dotnet nuget push *.nupkg --api-key [KEY] --source https://api.nuget.org/v3/index.json
```

## 版本号规范

所有包使用 **年.月.日.补丁** 格式，例如 `2026.04.28.1`。升级版本时修改对应 `.csproj` 中的 `<Version>` 字段。

## 项目架构

### 源码包（src/）

| 包名 | 用途 |
|------|------|
| `WBC66.Core` | 聚合包，依赖并重导出其他核心包 |
| `Easy.Common.Core` | 通用工具：字符串/时间/加密/HTTP/钉钉通知等扩展方法 |
| `Easy.Cache.Core` | 统一缓存接口，支持内存缓存和 Redis（CSRedisCore） |
| `Easy.SqlSugar.Core` | SqlSugar ORM 企业级封装：多库、仓储模式、雪花ID |
| `Easy.EF.Core` | Entity Framework Core 仓储模式封装 |
| `Easy.DynamicApi` | 动态 API 路由生成（基于 Panda.DynamicWebApi） |
| `Easy.Bogus.Core` | 中文虚拟数据生成（基于 Bogus） |
| `WBC66.Serilog.Core` | Serilog 日志封装，支持 File/Console/Elasticsearch |
| `WBC66.Nlog.Core` | NLog 日志封装，支持 ElasticSearch 输出 |
| `WBC66.Autofac.Core` | Autofac 容器集成，支持自动扫描注入和 AOP |
| `WBC66.WeiXin.Core` | 微信 API 集成（SKIT.FlurlHttpClient） |

### 测试项目（test/）

- **UnitTest**（.NET 6.0 / MSTest）：各功能模块的单元测试，使用 `BaseUnitTest` 作为基类配置依赖注入
- **WebApi.Test**（.NET 8.0）：完整 ASP.NET Core Web 应用，演示所有包的实际用法

## 核心设计模式

### Easy.SqlSugar.Core 仓储模式

```csharp
// 实体类继承 BaseSugarModel（自动推断主键类型）
public class User : BaseSugarModel<long> { }

// 仓储继承 BaseSqlSugarRepository，标记生命周期接口
public class UserRepository : BaseSqlSugarRepository<User>, ISingleton
{
    public UserRepository(ISqlSugarClient db) : base(db) { }
}

// 服务继承 BaseSqlSugarService
public class UserService : BaseSqlSugarService<User, IUserRepository>, ISingleton
{
    public UserService(IUserRepository repo) : base(repo) { }
}
```

常用仓储方法：`GetSingle`、`GetList`、`QueryPage`、`Insert`、`InsertReturnIdentity`、`InsertOrUpdate`、`Update`、`Delete`、`DeleteByIds`、`DbContextBeginTransaction`、`SqlQuery<T>`

### Easy.Cache.Core 缓存模式

```csharp
// 方法级缓存特性
[EasyCacheResult(60)]  // 缓存60秒
public object GetData(int id) { ... }

// 注入使用（工厂模式支持切换多个 Redis 实例）
public class MyService(IEasyCacheServiceFactory factory)
{
    private IEasyCacheService _cache = factory.GetCacheService("IdentityServerCache");
}
```

### WBC66.Autofac.Core 自动注入规则

- 类名以 `Service`、`Repository`、`Dao` 结尾的类**自动扫描注入**
- 通过实现接口控制生命周期：`ITransient`、`ISingleton`、`IScoped`
- 不符合命名规则的类需手动标记上述接口

### WBC66.Serilog.Core 配置方式

```csharp
// 方式1：代码配置
builder.Host.AddSerilogHost(filePath, ignoredSources, outputTemplate);

// 方式2：JSON 配置（推荐）
builder.Host.AddSerilogHostJson(configuration);
```

## 多数据库配置

SqlSugar 通过 appsettings.json 的 `DBS` 节点配置，`DBType` 值：0=MySQL、1=SqlServer、2=SQLite、5=PostgreSQL、6=Oracle。

```json
{
  "DBS": [
    { "ConfigId": "default", "DBType": 0, "ConnectionString": "..." }
  ]
}
```

## 关键依赖包版本

- SqlSugarCore: 5.1.4.x
- Serilog.AspNetCore: 8.0.1
- Autofac: 8.x
- CSRedisCore: 3.8.804
- Castle.Core（AOP）: 5.1.1
- Yitter.IdGenerator（雪花ID）: 1.0.14

## NuGet 私有源

项目配置了私有 BaGet 源（`NuGet.Config`），需要允许 HTTP 连接：
```xml
<packageSource allowInsecureConnections="true" disableTLSCertificateValidation="true" key="baget" />
```
