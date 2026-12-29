using System.Security.Cryptography;
using System.Text;

namespace Easy.Common.Core;

/// <summary>
/// 哈希、签名与密码加密扩展方法
/// </summary>
public static class CryptoExtensions
{
    /// <summary>
    /// 计算字符串的 32 位大写 MD5 哈希
    /// </summary>
    /// <param name="source">待加密字符串</param>
    /// <returns>32 位大写十六进制哈希字符串</returns>
    public static string Md5For32(string source)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source), "待加密字符串不能为空。");
        }
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(source)));
    }

    /// <summary>
    /// 计算字符串的 16 位大写 MD5 哈希（取完整哈希第 5 到 12 字节）
    /// </summary>
    /// <param name="source">待加密字符串</param>
    /// <returns>16 位大写十六进制哈希字符串</returns>
    public static string Md5For16(string source)
    {
        if (source == null)
        {
            throw new ArgumentNullException(nameof(source), "待加密字符串不能为空。");
        }
        return Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(source)), 4, 8);
    }

    /// <summary>
    /// 密码加密：密码 MD5 后拼接创建时间再做一次 MD5
    /// </summary>
    /// <param name="password">要加密的密码</param>
    /// <param name="createTime">创建时间，用于混淆</param>
    /// <returns>32 位大写加密字符串</returns>
    public static string EnPassword(string password, DateTime createTime)
    {
        var dtStr = createTime.ToString("yyyyMMddHHmmss");
        var md5 = Md5For32(password);
        return Md5For32(md5 + dtStr);
    }

    /// <summary>
    /// 生成钉钉机器人 HmacSHA256 签名并对结果做 URL 编码
    /// </summary>
    /// <param name="timestamp">毫秒时间戳</param>
    /// <param name="secret">机器人加签密钥</param>
    /// <returns>URL 编码后的签名</returns>
    public static string HmacSHA256(long timestamp, string secret)
    {
        if (secret == null)
        {
            throw new ArgumentNullException(nameof(secret), "签名密钥不能为空。");
        }
        var signString = $"{timestamp}\n{secret}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var signData = hmac.ComputeHash(Encoding.UTF8.GetBytes(signString));
        return Uri.EscapeDataString(Convert.ToBase64String(signData));
    }
}
