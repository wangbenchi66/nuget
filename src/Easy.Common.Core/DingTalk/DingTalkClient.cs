using System.Text;

namespace Easy.Common.Core;

/// <summary>
/// 钉钉机器人客户端
/// </summary>
public class DingTalkClient
{
    /// <summary>
    /// 全局共享的 HttpClient，避免每次请求创建新实例导致套接字耗尽
    /// </summary>
    private static readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    /// <summary>
    /// 机器人加签密钥
    /// </summary>
    private readonly string _sec;

    /// <summary>
    /// 机器人 access_token
    /// </summary>
    private readonly string _accessToken;

    /// <summary>
    /// 创建钉钉机器人客户端
    /// </summary>
    /// <param name="sec">机器人加签密钥</param>
    /// <param name="accessToken">机器人 access_token</param>
    public DingTalkClient(string sec, string accessToken)
    {
        if (string.IsNullOrWhiteSpace(sec))
        {
            throw new ArgumentNullException(nameof(sec), "钉钉机器人加签密钥不能为空。");
        }
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new ArgumentNullException(nameof(accessToken), "钉钉机器人 access_token 不能为空。");
        }
        _sec = sec;
        _accessToken = accessToken;
    }

    /// <summary>
    /// 获取带签名和 token 的机器人推送地址
    /// </summary>
    /// <returns>带 timestamp 和 sign 参数的推送 URL</returns>
    private string GetUrl()
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var sign = CryptoExtensions.HmacSHA256(timestamp, _sec);
        return $"https://oapi.dingtalk.com/robot/send?access_token={_accessToken}&timestamp={timestamp}&sign={sign}";
    }

    /// <summary>
    /// 发送文本消息
    /// </summary>
    /// <param name="msg">文本消息内容</param>
    /// <returns>发送成功返回 true，否则返回 false</returns>
    public async Task<bool> SendTextMsgAsync(string msg)
    {
        var param = new
        {
            msgtype = "text",
            text = new
            {
                content = msg
            }
        };
        return await PostAsync(GetUrl(), param.ToJson());
    }

    /// <summary>
    /// 发送链接消息
    /// </summary>
    /// <param name="title">消息标题</param>
    /// <param name="text">消息内容</param>
    /// <param name="picUrl">图片地址</param>
    /// <param name="messageUrl">点击跳转地址</param>
    /// <returns>发送成功返回 true，否则返回 false</returns>
    public async Task<bool> SendLinkMsgAsync(string title, string text, string picUrl, string messageUrl)
    {
        var param = new
        {
            msgtype = "link",
            link = new
            {
                text,
                title,
                picUrl,
                messageUrl
            }
        };
        return await PostAsync(GetUrl(), param.ToJson());
    }

    /// <summary>
    /// 发送 markdown 消息
    /// </summary>
    /// <param name="title">消息标题</param>
    /// <param name="text">markdown 内容</param>
    /// <returns>发送成功返回 true，否则返回 false</returns>
    public async Task<bool> SendMarkdownMsgAsync(string title, string text)
    {
        var param = new
        {
            msgtype = "markdown",
            markdown = new
            {
                title,
                text
            }
        };
        return await PostAsync(GetUrl(), param.ToJson());
    }

    /// <summary>
    /// 发送 JSON 请求到钉钉机器人
    /// </summary>
    /// <param name="url">推送地址</param>
    /// <param name="param">JSON 请求体</param>
    /// <returns>响应成功返回 true，异常或非成功状态码返回 false</returns>
    private async Task<bool> PostAsync(string url, string param)
    {
        if (url.IsNull())
        {
            Console.WriteLine("请检查秘钥是否填写");
            return false;
        }
        try
        {
            using var httpContent = new StringContent(param, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(url, httpContent);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"钉钉推送请求失败: {ex.Message}");
        }
        catch (TaskCanceledException ex)
        {
            Console.WriteLine($"钉钉推送请求超时: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"钉钉推送请求异常: {ex.Message}");
        }
        return false;
    }
}
