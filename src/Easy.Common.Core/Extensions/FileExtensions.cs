using System.Text;

namespace Easy.Common.Core;

/// <summary>
/// 文件相关扩展方法
/// </summary>
public static class FileExtensions
{
    /// <summary>
    /// 静态构造函数：注册代码页编码提供程序，只需执行一次
    /// </summary>
    static FileExtensions()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    /// <summary>
    /// 获取文件路径所在文件夹的路径
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>文件夹路径，没有目录部分时返回空字符串或 null</returns>
    public static string? GetDirectoryName(string filePath)
    {
        return Path.GetDirectoryName(filePath);
    }

    /// <summary>
    /// 获取文件夹下的文件名称（支持子目录及模糊匹配）
    /// </summary>
    /// <param name="filePath">文件夹路径</param>
    /// <param name="searchPattern">文件模糊匹配规则</param>
    /// <param name="searchOption">遍历范围</param>
    /// <returns>匹配到的文件完整路径数组</returns>
    public static string[] GetFiles(string filePath, string searchPattern = "*.*", SearchOption searchOption = SearchOption.AllDirectories)
    {
        return Directory.GetFiles(filePath, searchPattern, searchOption);
    }

    /// <summary>
    /// 获取文件内容，文件不存在时返回 null
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>文件文本内容，文件不存在时返回 null</returns>
    public static string? GetFileContent(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return null;
        }
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var sr = new StreamReader(fs);
        return sr.ReadToEnd();
    }

    /// <summary>
    /// 异步获取文件内容，文件不存在时返回 null
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>文件文本内容，文件不存在时返回 null</returns>
    public static async Task<string?> GetFileContentAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return null;
        }
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096, useAsync: true);
        using var sr = new StreamReader(fs);
        return await sr.ReadToEndAsync();
    }

    /// <summary>
    /// 获取文件信息，文件不存在时返回 null
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>文件信息对象，文件不存在时返回 null</returns>
    public static FileInfo? GetFileInfo(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return null;
        }
        return new FileInfo(filePath);
    }

    /// <summary>
    /// 备份文件
    /// </summary>
    /// <param name="filePath">待备份文件路径</param>
    /// <param name="backupPath">备份目标路径，为空时在源文件同目录生成带时间戳的备份文件名</param>
    /// <returns>备份成功返回 true，源文件不存在返回 false</returns>
    public static bool FileBackup(string filePath, string? backupPath = null)
    {
        if (!File.Exists(filePath))
        {
            return false;
        }
        if (string.IsNullOrWhiteSpace(backupPath))
        {
            var fileName = Path.GetFileNameWithoutExtension(filePath);
            var fileExtension = Path.GetExtension(filePath);
            var directoryName = GetDirectoryName(filePath) ?? string.Empty;
            backupPath = Path.Combine(directoryName, $"{fileName}_{DateTime.Now:yyyyMMddHHmmssfff}{fileExtension}");
        }
        File.Copy(filePath, backupPath);
        return true;
    }

    /// <summary>
    /// 创建文件并写入内容，文件已存在时不覆盖
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <param name="content">文件内容</param>
    public static void CreateFile(string filePath, string content)
    {
        if (File.Exists(filePath))
        {
            return;
        }
        CreateDirectory(filePath);
        File.WriteAllText(filePath, content, Encoding.UTF8);
    }

    /// <summary>
    /// 创建文件夹，已存在时按参数决定是否创建
    /// </summary>
    /// <param name="path">文件夹路径或文件路径（传入文件路径时自动取其所在文件夹）</param>
    /// <param name="isCreate">是否创建文件夹，默认 true</param>
    public static void CreateDirectory(string path, bool isCreate = true)
    {
        // 判断是文件路径还是文件夹路径，如果是文件路径则获取文件夹路径
        var directoryPath = Path.GetExtension(path).IsNull() ? path : GetDirectoryName(path);
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            throw new ArgumentException("文件路径错误。", nameof(path));
        }
        if (!Directory.Exists(directoryPath) && isCreate)
        {
            Directory.CreateDirectory(directoryPath);
        }
    }
}
