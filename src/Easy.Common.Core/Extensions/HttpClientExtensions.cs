using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using System.Text.Json;
using FileParameter = Easy.Common.Core.HttpClientFactoryExtensions.FileParameter;

namespace Easy.Common.Core;

/// <summary>
/// HttpClient 扩展方法
/// </summary>
public static class HttpClientExtensions
{
    /// <summary>
    /// 默认 JSON 序列化选项
    /// </summary>
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// 类型到可读属性数组的缓存，避免上传请求重复反射
    /// </summary>
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _propertyCache = new();

    /// <summary>
    /// GET 请求并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="client">HttpClient</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> GetAsync<T>(this HttpClient client, string requestUri, CancellationToken cancellationToken = default)
    {
        using var response = await client.GetAsync(requestUri, cancellationToken);
        return await DeserializeResponseAsync<T>(response, cancellationToken);
    }

    /// <summary>
    /// POST JSON 请求并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="client">HttpClient</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="data">请求参数，序列化为 JSON 请求体</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> PostAsync<T>(this HttpClient client, string requestUri, object data, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(data, _jsonOptions);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(requestUri, content, cancellationToken);
        return await DeserializeResponseAsync<T>(response, cancellationToken);
    }

    /// <summary>
    /// POST 表单请求并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="client">HttpClient</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="data">请求参数，其公开可读属性作为表单字段</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> PostFormAsync<T>(this HttpClient client, string requestUri, object data, CancellationToken cancellationToken = default)
    {
        var dict = new Dictionary<string, string>();
        foreach (var prop in GetReadableProperties(data.GetType()))
        {
            var val = prop.GetValue(data);
            if (val != null)
            {
                dict[prop.Name] = val.ToString()!;
            }
        }

        using var content = new FormUrlEncodedContent(dict);
        using var response = await client.PostAsync(requestUri, content, cancellationToken);
        return await DeserializeResponseAsync<T>(response, cancellationToken);
    }

    /// <summary>
    /// POST multipart 请求并返回反序列化对象
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="client">HttpClient</param>
    /// <param name="requestUri">请求地址</param>
    /// <param name="data">请求参数，支持 FileParameter、IEnumerable&lt;FileParameter&gt; 或普通表单字段</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    public static async Task<T> PostMultipartAsync<T>(this HttpClient client, string requestUri, object data, CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();

        foreach (var prop in GetReadableProperties(data.GetType()))
        {
            var val = prop.GetValue(data);
            if (val == null)
            {
                continue;
            }

            if (val is FileParameter file)
            {
                var fileContent = new ByteArrayContent(file.Content);
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
                form.Add(fileContent, prop.Name, file.FileName);
            }
            else if (val is IEnumerable<FileParameter> files)
            {
                foreach (var f in files)
                {
                    var fileContent = new ByteArrayContent(f.Content);
                    fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(f.ContentType);
                    form.Add(fileContent, prop.Name, f.FileName);
                }
            }
            else
            {
                form.Add(new StringContent(val.ToString()!), prop.Name);
            }
        }

        using var response = await client.PostAsync(requestUri, form, cancellationToken);
        return await DeserializeResponseAsync<T>(response, cancellationToken);
    }

    /// <summary>
    /// 读取并反序列化响应内容
    /// </summary>
    /// <typeparam name="T">返回类型</typeparam>
    /// <param name="response">HTTP 响应</param>
    /// <param name="cancellationToken">取消令牌</param>
    /// <returns>反序列化后的返回对象</returns>
    private static async Task<T> DeserializeResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (typeof(T) == typeof(string))
        {
            return (T)(object)content;
        }

        return JsonSerializer.Deserialize<T>(content, _jsonOptions)!;
    }

    /// <summary>
    /// 获取类型的所有公开可读实例属性（不含索引器）
    /// </summary>
    /// <param name="type">目标类型</param>
    /// <returns>可读属性数组</returns>
    private static PropertyInfo[] GetReadableProperties(Type type)
    {
        return _propertyCache.GetOrAdd(type, t => t
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .ToArray());
    }
}
