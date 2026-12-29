using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Easy.Common.Core;

/// <summary>
/// HttpContext 扩展方法
/// </summary>
public static class HttpContextExtensions
{
    /// <summary>
    /// 从 HttpContext 中获取客户端 IP 地址
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>客户端 IP 地址，无法获取时返回“未知IP”</returns>
    public static string GetClientIp(this HttpContext context)
    {
        // 优先读取 X-Forwarded-For
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            // X-Forwarded-For 可能包含多个 IP，取第一个非空项
            var firstIp = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (firstIp.Length > 0 && !string.IsNullOrWhiteSpace(firstIp[0]))
            {
                return firstIp[0];
            }
        }
        // 其次读取 X-Real-IP
        var realIp = context.Request.Headers["X-Real-IP"].ToString();
        if (!string.IsNullOrWhiteSpace(realIp))
        {
            return realIp.Trim();
        }
        // 最后使用 RemoteIpAddress
        return context.Connection.RemoteIpAddress?.ToString() ?? "未知IP";
    }

    /// <summary>
    /// 获取当前用户的 UserId（ClaimType.NameIdentifier）
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>UserId，未认证或不存在时返回 null</returns>
    public static string? GetUserId(this HttpContext context)
    {
        return context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    /// <summary>
    /// 获取当前用户的用户名（ClaimType.Name）
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>用户名，未认证或不存在时返回 null</returns>
    public static string? GetUserName(this HttpContext context)
    {
        return context.User?.Identity?.Name;
    }

    /// <summary>
    /// 判断当前用户是否已认证
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>已认证返回 true，否则返回 false</returns>
    public static bool IsAuthenticated(this HttpContext context)
    {
        return context.User?.Identity?.IsAuthenticated ?? false;
    }

    /// <summary>
    /// 获取指定的 Claim 值
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <param name="claimType">Claim 类型</param>
    /// <returns>Claim 值，不存在时返回 null</returns>
    public static string? GetClaimValue(this HttpContext context, string claimType)
    {
        return context.User?.FindFirst(claimType)?.Value;
    }

    /// <summary>
    /// 获取请求的完整 URL
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>包含协议、主机、路径和查询字符串的完整 URL</returns>
    public static string GetRequestUrl(this HttpContext context)
    {
        var request = context.Request;
        return $"{request.Scheme}://{request.Host}{request.Path}{request.QueryString}";
    }

    /// <summary>
    /// 获取请求的 User-Agent
    /// </summary>
    /// <param name="context">HTTP 上下文</param>
    /// <returns>User-Agent 字符串，不存在时返回 null</returns>
    public static string? GetUserAgent(this HttpContext context)
    {
        return context.Request.Headers["User-Agent"].FirstOrDefault();
    }
}
