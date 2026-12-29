# Easy NuGet 包套件

企业级 ASP.NET Core 基础设施包集合，提供数据访问、缓存、日志、依赖注入等开箱即用的封装。

## Language

### 数据访问层

**Repository（仓储）**：
数据访问层的唯一实现单元，继承 `BaseSqlSugarRepository<T>` 并实现 `IBaseSqlSugarRepository<T>`，直接封装数据库的增删改查操作。业务代码通过注入 `IBaseSqlSugarRepository<T>` 接口来访问数据。
_Avoid_：不要把 Repository 当作业务层使用；不要直接在控制器中注入 Repository（应通过 Service 中转）。

**Service（服务）**：
业务逻辑层，通过构造注入 Repository 来组合数据访问能力，本身不应直接操作数据库。`BaseSqlSugarService<T>` 继承 `SimpleClient<T>` 是历史遗留设计，不符合分层原则，新代码不应使用。
_Avoid_：`BaseSqlSugarService<T>`（直接继承 ORM 客户端的 Service 基类）。

**Entity（实体）**：
ORM 映射的数据库表对应类。三层继承结构：`BaseSugarModel`（空基类，保持纯净）→ `BaseSugarModel<TKey>`（加主键 `Id`）→ `BaseAuditModel<TKey>`（加审计字段：创建时间、更新时间、软删除等）→ 具体实体类。需要审计字段的实体继承 `BaseAuditModel<TKey>`；不需要的（如日志表、字典表）直接继承 `BaseSugarModel<TKey>`；联合主键或无标准 `Id` 的表直接继承 `BaseSugarModel`。
_Avoid_：Model（在本项目中 Model 特指视图模型或 DTO，不指数据库实体）。

### 缓存层

**缓存服务（Cache Service）**：
统一的缓存抽象接口 `IEasyCacheService`，屏蔽内存缓存与 Redis 的实现差异。通过 `IEasyCacheServiceFactory.Create(name)` 按名称获取具体实例。
_Avoid_：直接使用 `CSRedisClient` 或 `IMemoryCache`。

### 依赖注入

**生命周期标记接口**：
`ITransient`、`ISingleton`、`IScoped` 三个纯标记接口，标注在业务类上由 Autofac 自动扫描注册，无需手动调用 `services.AddXxx`。
