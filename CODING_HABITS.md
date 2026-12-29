# 代码习惯文档

本文档记录本项目的代码风格、命名规范和架构惯例，供开发时参考。

---

## 项目架构习惯

**分层严格，依赖方向单向**

```
Entity → IRepository → Repository → IServices → Services → WeChat/其他模块 → WebApi
```

禁止反向依赖，例如 `NetCore.Core` 不能引用 `NetCore.WeChat`。

**自动 DI 而非手动注册**

实现 `IScoped`（请求级）或 `ISingleton`（单例）接口，Autofac 自动扫描装配，不需要在 `InitSetup.cs` 中手动 `AddSingleton/AddScoped`。

**GlobalUsings 集中管理 using**

每个项目有自己的 `GlobalUsings.cs`，项目内大量文件共用的命名空间统一放进去。文件级 `using` 只保留该文件专用的、不通用的引用（如 `System.Xml`、`System.Text.RegularExpressions`）。

---

## 命名习惯

**类名后缀表达职责**

| 后缀 | 职责 |
|------|------|
| `XxxRepository` / `IXxxRepository` | 数据仓储 |
| `XxxService` / `IXxxService` | 业务服务 |
| `XxxApis` | 动态 API 端点（自动去掉 `Apis` 后缀映射路由） |
| `XxxSetup` | DI/中间件注册扩展 |
| `XxxManager` | 跨类共享状态管理（如 Token） |
| `XxxFactory` | 创建/持有对象实例 |

- 接口前缀 `I`，实现类与接口同名去掉 `I`
- 缓存 Key 使用冒号分隔层级，如 `Wx:Token:OfficialAccount`、`Wx:Login:QrCode:{ticket}`

---

## 缩进与格式习惯

**基础**：4 空格缩进，Visual Studio 默认 Allman 风格。

**多参数链式调用换行规则**：

- 第一个参数跟在 `(` 后同行
- Lambda / 复杂参数的内容另起一行，相对当前层级缩进 4 空格
- 末尾简单参数（如超时秒数）另起一行，与内层参数平齐
- 收口 `);` 与末尾参数同缩进

```csharp
// ✅ 正确示例
return _cacheService.GetOrAddAsync(WeChatCacheKeys.WebCode(code), () =>
    _factory.OfficialAccount.ExecuteSnsOAuth2AccessTokenAsync(
        new SnsOAuth2AccessTokenRequest
        {
            Code      = code,
            GrantType = "authorization_code"
        }),
    7200);
```

**对象初始化器**：`{` 另起一行，属性各占一行，`}` 与 `new` 对齐。

**字段赋值**：不做手动等号对齐，保持正常单空格（编译器格式化后不会保留手动填充的空格）：
```csharp
// ✅ 正确
_factory = factory;
_tokenManager = tokenManager;
_cacheService = cacheService;
```

## 注释规范

所有 public / private 方法必须写完整 XML 注释：

```csharp
/// <summary>
/// 通过 code 换取网页授权 access_token
/// </summary>
/// <param name="code">微信回调返回的 code，有效期 5 分钟且只能使用一次</param>
/// <returns>包含 access_token、openId 等信息的响应对象</returns>
public Task<SnsOAuth2AccessTokenResponse> GetWebAccessTokenAsync(string code)
```

- `<summary>` 描述方法作用
- `<param name="xxx">` 每个参数都要注释说明含义
- `<returns>` 说明返回值含义，不只写类型名

**不压行**：方法体超过一个表达式时必须换行，链式调用按逻辑断行，不强行写成一行。

---

## 编码习惯

**优先使用 SDK，不手写 HTTP**

有官方/第三方 SDK 的，直接用（如微信用 SKIT SDK，不自己写 `HttpClient.GetAsync`）。只在兼容旧接口签名时才保留原始 HTTP 调用。

**缓存统一经 `GetOrAddAsync`**

不直接 Get 再判断 null 再 Add，用 `GetOrAddAsync` 一步完成。

**API 方法直接 `=> await xxx`，减少多余变量**

```csharp
public async Task<string> SendTemplateMessage(string postData)
    => await _weChatServiceV2.SendTemplateMessage(postData);
```

**构造函数字段赋值等号对齐**

```csharp
_factory      = factory;
_tokenManager = tokenManager;
_cacheService = cacheService;
```

**统一响应用 `ApiResult.Ok()` / `ApiResult.Fail()`**

不在 API 层直接返回原始对象。

**硬编码配置必须移入 `appsettings.json`**

通过 `IOptions<T>` 读取，不在代码里写死 AppId / Secret / Token 等敏感值。

---

## 微信模块惯例

| 类 | 生命周期 | 职责 |
|----|---------|------|
| `WeChatClientFactory` | 单例 | 持有 SDK 客户端，全局复用，不每次 new |
| `WeChatTokenManager` | Scoped | 唯一 access_token 来源，统一缓存 key |
| `WeChatCacheKeys` | 静态类 | 所有缓存 Key 常量集中定义 |

- 用组合注入 `WeChatClientFactory`，不用继承来共享 client
- 缓存 Key 命名风格：`Wx:层级:业务`，如 `Wx:Token:OfficialAccount`

---

## 不删除原则

不删除未使用的方法和注释，除非明确说明要进行**代码清理或优化**才清理。
