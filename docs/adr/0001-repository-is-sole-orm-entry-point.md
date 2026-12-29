# Repository 是唯一的 ORM 数据访问入口

早期为了让 Service 层也能直接调用 ORM 操作，`BaseSqlSugarService<T>` 设计为继承 `SimpleClient<T>`，导致 Service 和 Repository 的公开接口几乎完全相同。这违反了分层原则：Service 层应只包含业务逻辑，通过注入 Repository 来访问数据。

决定：新代码中 Service 只注入 `IBaseSqlSugarRepository<T>`，不继承 `BaseSqlSugarService<T>`。`BaseSqlSugarService<T>` 保留在包中以维持向后兼容，但不再作为推荐的继承基类。

## Considered Options

- 移除 `BaseSqlSugarService<T>`：会造成已发布 NuGet 包的破坏性变更，代价过高。
- 保留并标记废弃：选择此方案，向后兼容优先。
