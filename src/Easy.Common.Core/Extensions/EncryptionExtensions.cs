using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Easy.Common.Core;

/// <summary>
/// 加密解密扩展方法（GZip 压缩 + AES-GCM 加密 + Base64Url 编码）
/// </summary>
public static class EncryptionExtensions
{
    /// <summary>
    /// AES-GCM nonce 长度（字节）
    /// </summary>
    private const int NonceSize = 12;

    /// <summary>
    /// AES-GCM 认证标签长度（字节）
    /// </summary>
    private const int TagSize = 16;

    /// <summary>
    /// 压缩后加密并缩短为 Base64Url 字符串
    /// </summary>
    /// <param name="plainText">待加密明文</param>
    /// <param name="key">密钥，任意长度字符串，内部经 SHA-256 派生为 256 位密钥；同一密钥才能解密</param>
    /// <returns>Base64Url 编码的密文，格式为 nonce + 认证标签 + 密文</returns>
    public static string EncryptAndShorten(string plainText, string key)
    {
        if (plainText == null)
        {
            throw new ArgumentNullException(nameof(plainText), "待加密明文不能为空。");
        }
        ValidateKey(key);

        var compressed = Compress(plainText);
        var nonce = new byte[NonceSize];
        RandomNumberGenerator.Fill(nonce);
        var tag = new byte[TagSize];
        var cipher = new byte[compressed.Length];
        var keyBytes = DeriveKey(key);

        using (var aes = CreateAesGcm(keyBytes))
        {
            aes.Encrypt(nonce, compressed, cipher, tag);
        }

        var result = new byte[NonceSize + TagSize + cipher.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, result, NonceSize, TagSize);
        Buffer.BlockCopy(cipher, 0, result, NonceSize + TagSize, cipher.Length);

        var base64 = Convert.ToBase64String(result);
        return base64.Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    /// <summary>
    /// 解密并还原 Base64Url 密文
    /// </summary>
    /// <param name="cipherText">加密时生成的 Base64Url 密文字符串</param>
    /// <param name="key">与加密时相同的密钥</param>
    /// <returns>解密还原后的明文</returns>
    public static string DecryptAndUnshorten(string cipherText, string key)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
        {
            throw new ArgumentException("密文不能为空。", nameof(cipherText));
        }
        ValidateKey(key);

        var base64 = cipherText.Replace('-', '+').Replace('_', '/');
        var remainder = base64.Length % 4;
        if (remainder > 0)
        {
            base64 = base64.PadRight(base64.Length + (4 - remainder), '=');
        }
        var data = Convert.FromBase64String(base64);
        if (data.Length < NonceSize + TagSize)
        {
            throw new CryptographicException("密文长度不正确，无法解密。");
        }

        var nonce = data.AsSpan(0, NonceSize);
        var tag = data.AsSpan(NonceSize, TagSize);
        var cipher = data.AsSpan(NonceSize + TagSize);
        var plain = new byte[cipher.Length];
        var keyBytes = DeriveKey(key);

        using (var aes = CreateAesGcm(keyBytes))
        {
            try
            {
                aes.Decrypt(nonce, cipher, tag, plain);
            }
            catch (CryptographicException ex)
            {
                throw new CryptographicException("解密失败：密钥不正确或密文已被篡改。", ex);
            }
        }

        return Decompress(plain);
    }

    /// <summary>
    /// 校验密钥是否为空
    /// </summary>
    /// <param name="key">密钥</param>
    private static void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("密钥不能为空。", nameof(key));
        }
    }

    /// <summary>
    /// 通过 SHA-256 将任意长度密钥派生为 256 位密钥
    /// </summary>
    /// <param name="key">原始密钥</param>
    /// <returns>32 字节密钥</returns>
    private static byte[] DeriveKey(string key)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(key));
    }

    /// <summary>
    /// 创建 AES-GCM 实例
    /// </summary>
    /// <param name="keyBytes">32 字节密钥</param>
    /// <returns>AES-GCM 实例</returns>
    private static AesGcm CreateAesGcm(byte[] keyBytes)
    {
#if NET8_0_OR_GREATER
        return new AesGcm(keyBytes, TagSize);
#else
        return new AesGcm(keyBytes);
#endif
    }

    /// <summary>
    /// 使用 GZip 压缩字符串（UTF-8 字节）
    /// </summary>
    /// <param name="data">待压缩字符串</param>
    /// <returns>压缩后的字节数组</returns>
    private static byte[] Compress(string data)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            var bytes = Encoding.UTF8.GetBytes(data);
            gzip.Write(bytes, 0, bytes.Length);
        }
        return output.ToArray();
    }

    /// <summary>
    /// 使用 GZip 解压字节数组并还原字符串
    /// </summary>
    /// <param name="data">压缩后的字节数组</param>
    /// <returns>解压后的字符串</returns>
    private static string Decompress(byte[] data)
    {
        using var input = new MemoryStream(data);
        using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return Encoding.UTF8.GetString(output.ToArray());
    }
}
