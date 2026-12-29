namespace Easy.Common.Core;

/// <summary>
/// IHttpClientFactory 扩展方法，内部复用 HttpClientExtensions 的请求实现
/// </summary>
public static class HttpClientFactoryExtensions
{
    /// <summary>
    /// GET 请求并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="factory">HTTP 客户端工厂</param>
    /// <param name="clientName">请求客户端名称</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> GetAsync<T>(this IHttpClientFactory factory, string clientName, string requestUri, CancellationToken cancellationToken = default)
    {
        var client = factory.CreateClient(clientName);
        return await client.GetAsync<T>(requestUri, cancellationToken);
    }

    /// <summary>
    /// POST JSON 请求并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="factory">HTTP 客户端工厂</param>
    /// <param name="clientName">请求客户端名称</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="data">请求参数，序列化为 JSON 请求体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> PostAsync<T>(this IHttpClientFactory factory, string clientName, string requestUri, object data, CancellationToken cancellationToken = default)
    {
        var client = factory.CreateClient(clientName);
        return await client.PostAsync<T>(requestUri, data, cancellationToken);
    }

    /// <summary>
    /// POST 表单数据并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="factory">HTTP 客户端工厂</param>
    /// <param name="clientName">请求客户端名称</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="data">请求参数，其公开可读属性作为表单字段</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> PostFormAsync<T>(this IHttpClientFactory factory, string clientName, string requestUri, object data, CancellationToken cancellationToken = default)
    {
        var client = factory.CreateClient(clientName);
        return await client.PostFormAsync<T>(requestUri, data, cancellationToken);
    }

    /// <summary>
    /// POST multipart 请求并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="factory">HTTP 客户端工厂</param>
    /// <param name="clientName">请求客户端名称</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="data">请求参数，支持 FileParameter、IEnumerable&lt;FileParameter&gt; 或普通表单字段</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> PostMultipartAsync<T>(this IHttpClientFactory factory, string clientName, string requestUri, object data, CancellationToken cancellationToken = default)
    {
        var client = factory.CreateClient(clientName);
        return await client.PostMultipartAsync<T>(requestUri, data, cancellationToken);
    }

    /// <summary>
    /// 文件参数
    /// </summary>
    public class FileParameter
    {
        /// <summary>
        /// 文件内容
        /// </summary>
        public byte[] Content { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// 文件名称
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// 文件类型
        /// </summary>
        public string ContentType { get; set; } = "application/octet-stream";
    }
}
