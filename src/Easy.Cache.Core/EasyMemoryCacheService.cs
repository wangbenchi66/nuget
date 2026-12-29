using System.Collections.Concurrent;
using CSRedis;
using Microsoft.Extensions.Caching.Memory;

namespace Easy.Cache.Core;

public class EasyMemoryCacheService : IEasyCacheService
{
    private readonly IMemoryCache _memoryCache;
    // 自行维护键集合，避免反射访问 IMemoryCache 私有字段（私有字段在 .NET 版本升级时会静默变更）
    private readonly ConcurrentDictionary<string, byte> _keys = new();

    public EasyMemoryCacheService(IMemoryCache memoryCache)
    {
        _memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache), "内存缓存实例不能为空。");
    }

    /// <summary>
    /// 添加缓存。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="value">缓存值。</param>
    /// <param name="expiration">过期时间（秒），小于 0 表示不过期。</param>
    /// <returns>是否写入成功。</returns>
    public bool Add(string key, object value, int expiration = -1)
    {
        ValidateKey(key);
        var options = BuildOptions(expiration);
        _memoryCache.Set(key, value, options);
        _keys.TryAdd(key, 0);
        return true;
    }

    /// <summary>
    /// 异步添加缓存。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="value">缓存值。</param>
    /// <param name="expiration">过期时间（秒），小于 0 表示不过期。</param>
    /// <returns>是否写入成功。</returns>
    public Task<bool> AddAsync(string key, object value, int expiration = -1)
    {
        return Task.FromResult(Add(key, value, expiration));
    }

    /// <summary>
    /// 批量添加缓存。
    /// </summary>
    /// <param name="keyValues">要写入的键值集合。</param>
    /// <param name="expiration">过期时间（秒），小于 0 表示不过期。</param>
    /// <returns>是否写入成功。</returns>
    public bool Batch(Dictionary<string, object> keyValues, int expiration = -1)
    {
        if (keyValues == null)
        {
            throw new ArgumentNullException(nameof(keyValues), "批量添加集合不能为空。");
        }

        foreach (var item in keyValues)
        {
            Add(item.Key, item.Value, expiration);
        }
        return true;
    }

    /// <summary>
    /// 批量添加缓存到hash中
    /// </summary>
    /// <param name="keyValues">要写入的键值集合。</param>
    /// <returns>是否写入成功。</returns>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="ArgumentNullException"></exception>
    public bool BatchHSet(string key, Dictionary<string, object> keyValues)
    {
        throw new NotSupportedException("内存缓存不支持批量 Hash 写入：请切换到 Redis 缓存以获得更高效的批量操作支持。");
    }

    /// <summary>
    /// 判断指定键是否存在。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <returns>是否存在。</returns>
    public bool Exists(string key)
    {
        ValidateKey(key);
        return _memoryCache.TryGetValue(key, out _);
    }

    /// <summary>
    /// 异步判断指定键是否存在。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <returns>是否存在。</returns>
    public Task<bool> ExistsAsync(string key)
    {
        ValidateKey(key);
        return Task.FromResult(_memoryCache.TryGetValue(key, out _));
    }

    /// <summary>
    /// 按模式查询缓存键。支持前缀匹配（如 "user:*"）和精确匹配。
    /// 注意：已过期但尚未被 IMemoryCache 淘汰的键可能仍出现在结果中。
    /// </summary>
    /// <param name="pattern">查询模式，支持末尾 * 通配符（如 "user:*"）</param>
    /// <returns>匹配的键列表</returns>
    public List<string> SearchKeys(string pattern)
    {
        ValidateKey(pattern);
        if (pattern.EndsWith("*"))
        {
            var prefix = pattern[..^1];
            return _keys.Keys.Where(k => k.StartsWith(prefix)).ToList();
        }
        return _keys.Keys.Where(k => k == pattern).ToList();
    }

    /// <summary>
    /// 获取缓存；未命中时通过委托回源并写入缓存。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <param name="func">回源委托。</param>
    /// <param name="expiration">过期时间（秒），小于 0 表示不过期。</param>
    /// <returns>缓存或回源结果。</returns>
    public T GetOrAdd<T>(string key, Func<T> func, int expiration = -1)
    {
        ValidateKey(key);
        if (func is null)
        {
            throw new ArgumentNullException(nameof(func), "回源委托不能为空。");
        }

        if (_memoryCache.TryGetValue(key, out var cached) && cached is T typed)
        {
            return typed;
        }

        var value = func();
        var options = BuildOptions(expiration);
        _memoryCache.Set(key, value, options);
        return value;
    }

    /// <summary>
    /// 根据键获取缓存值。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <returns>缓存值；未命中时返回默认值。</returns>
    public T Get<T>(string key)
    {
        ValidateKey(key);
        if (_memoryCache.TryGetValue(key, out var cached) && cached is T typed)
        {
            return typed;
        }

        return default!;
    }

    /// <summary>
    /// 异步获取缓存；未命中时通过委托回源并写入缓存。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <param name="func">回源委托。</param>
    /// <param name="expiration">过期时间（秒），小于 0 表示不过期。</param>
    /// <returns>缓存或回源结果。</returns>
    public async Task<T> GetOrAddAsync<T>(string key, Func<Task<T>> func, int expiration = -1)
    {
        ValidateKey(key);
        if (func is null)
        {
            throw new ArgumentNullException(nameof(func), "回源委托不能为空。");
        }

        var options = BuildOptions(expiration) ?? new MemoryCacheEntryOptions();
        _keys.TryAdd(key, 0);
        return await _memoryCache.GetOrCreateAsync(key, async entry =>
        {
            entry.SetOptions(options);
            return await func();
        })!;
    }

    /// <summary>
    /// 异步根据键获取缓存值。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <returns>缓存值；未命中时返回默认值。</returns>
    public Task<T> GetAsync<T>(string key)
    {
        return Task.FromResult(Get<T>(key));
    }

    /// <summary>
    /// 从 Hash 结构中读取指定字段。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <returns>字段值；未命中时返回默认值。</returns>
    public T HGet<T>(string key, string field)
    {
        ValidateKey(key);
        ValidateKey(field);

        if (_memoryCache.TryGetValue(key, out var hashObj) && hashObj is ConcurrentDictionary<string, object> hash)
        {
            if (hash.TryGetValue(field, out var value) && value is T typed)
            {
                return typed;
            }
        }

        return default!;
    }

    /// <summary>
    /// 异步从 Hash 结构中读取指定字段。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <returns>字段值；未命中时返回默认值。</returns>
    public Task<T> HGetAsync<T>(string key, string field)
    {
        return Task.FromResult(HGet<T>(key, field));
    }

    /// <summary>
    /// 判断 Hash 中是否存在指定字段。
    /// </summary>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <returns>字段是否存在。</returns>
    public bool HExists(string key, string field)
    {
        ValidateKey(key);
        ValidateKey(field);

        if (_memoryCache.TryGetValue(key, out var hashObj) && hashObj is ConcurrentDictionary<string, object> hash)
        {
            return hash.ContainsKey(field);
        }

        return false;
    }

    /// <summary>
    /// 异步判断 Hash 中是否存在指定字段。
    /// </summary>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <returns>字段是否存在。</returns>
    public Task<bool> HExistsAsync(string key, string field)
    {
        return Task.FromResult(HExists(key, field));
    }

    /// <summary>
    /// 向 Hash 结构写入字段值。
    /// </summary>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <param name="value">字段值。</param>
    /// <param name="expiration">过期时间（秒），小于 0 表示不过期。</param>
    /// <returns>是否写入成功。</returns>
    public bool HSet(string key, string field, object value, int expiration = -1)
    {
        ValidateKey(key);
        ValidateKey(field);

        var options = BuildOptions(expiration);
        var hash = _memoryCache.GetOrCreate(key, entry =>
        {
            if (options != null)
            {
                entry.SetOptions(options);
            }
            return new ConcurrentDictionary<string, object>();
        })!;

        hash[field] = value;
        if (options != null)
        {
            _memoryCache.Set(key, hash, options);
        }
        else
        {
            _memoryCache.Set(key, hash);
        }

        _keys.TryAdd(key, 0);
        return true;
    }

    /// <summary>
    /// 异步向 Hash 结构写入字段值。
    /// </summary>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <param name="value">字段值。</param>
    /// <param name="expiration">过期时间（秒），小于 0 表示不过期。</param>
    /// <returns>是否写入成功。</returns>
    public Task<bool> HSetAsync(string key, string field, object value, int expiration = -1)
    {
        return Task.FromResult(HSet(key, field, value, expiration));
    }

    /// <summary>
    /// 递增操作。
    /// 在多 Pod/多实例部署下，内存缓存不具备全局原子性与一致性，因此不支持。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="step">递增步长。</param>
    /// <returns>不返回结果，直接抛出异常。</returns>
    public long Increment(string key, long step = 1)
    {
        throw new NotSupportedException("内存缓存不支持递增功能：在多 Pod/多实例部署下无法保证全局原子性，请切换到 Redis 缓存。");
    }

    /// <summary>
    /// 异步递增操作。
    /// 在多 Pod/多实例部署下，内存缓存不具备全局原子性与一致性，因此不支持。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <param name="step">递增步长。</param>
    /// <returns>不返回结果，直接抛出异常。</returns>
    public Task<long> IncrementAsync(string key, long step = 1)
    {
        throw new NotSupportedException("内存缓存不支持递增功能：在多 Pod/多实例部署下无法保证全局原子性，请切换到 Redis 缓存。");
    }

    /// <summary>
    /// 获取分布式锁对象。
    /// 在多 Pod/多实例部署下，内存缓存无法实现跨实例互斥，因此不支持。
    /// </summary>
    /// <param name="name">锁名称。</param>
    /// <param name="timeoutSeconds">锁超时时间（秒）。</param>
    /// <param name="autoDelay">是否启用自动续期。</param>
    /// <returns>不返回结果，直接抛出异常。</returns>
    public CSRedisClientLock Lock(string name, int timeoutSeconds, bool autoDelay = true)
    {
        throw new NotSupportedException("内存缓存不支持分布式锁功能：在多 Pod/多实例部署下无法实现跨实例互斥，请切换到 Redis 缓存。");
    }

    /// <summary>
    /// 删除指定键。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <returns>是否删除成功。</returns>
    public bool Remove(string key)
    {
        ValidateKey(key);
        var exists = _memoryCache.TryGetValue(key, out _);
        _memoryCache.Remove(key);
        _keys.TryRemove(key, out _);
        return exists;
    }

    /// <summary>
    /// 异步删除指定键。
    /// </summary>
    /// <param name="key">缓存键。</param>
    /// <returns>是否删除成功。</returns>
    public Task<bool> RemoveAsync(string key)
    {
        ValidateKey(key);
        var exists = _memoryCache.TryGetValue(key, out _);
        _memoryCache.Remove(key);
        _keys.TryRemove(key, out _);
        return Task.FromResult(exists);
    }

    /// <summary>
    /// 订阅消息。
    /// 在多 Pod/多实例部署下，内存缓存不具备跨实例消息总线能力，因此不支持。
    /// </summary>
    /// <param name="channel">频道名称。</param>
    /// <param name="onMessage">消息回调。</param>
    public void Subscribe(string channel, Action<string> onMessage)
    {
        throw new NotSupportedException("内存缓存不支持订阅功能：在多 Pod/多实例部署下无法实现跨实例消息分发，请切换到 Redis 缓存。");
    }

    /// <summary>
    /// 发布消息。
    /// 在多 Pod/多实例部署下，内存缓存不具备跨实例消息总线能力，因此不支持。
    /// </summary>
    /// <param name="channel">频道名称。</param>
    /// <param name="body">消息内容。</param>
    /// <returns>不返回结果，直接抛出异常。</returns>
    public bool Publish(string channel, string body)
    {
        throw new NotSupportedException("内存缓存不支持发布功能：在多 Pod/多实例部署下无法实现跨实例消息分发，请切换到 Redis 缓存。");
    }

    /// <summary>
    /// 删除 Hash 中的指定字段。
    /// 内存缓存不支持此操作，因为 Hash 键值对是整体存储的，无法原子删除单个字段，请切换到 Redis 缓存。
    /// </summary>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <returns>不返回结果，直接抛出异常。</returns>
    public bool HSetRemove(string key, string field)
    {
        throw new NotSupportedException("内存缓存不支持 Hash 字段删除操作：Hash 键值对以整体存储，无法原子删除单个字段，请切换到 Redis 缓存。");
    }

    /// <summary>
    /// 异步删除 Hash 中的指定字段。
    /// 内存缓存不支持此操作，因为 Hash 键值对是整体存储的，无法原子删除单个字段，请切换到 Redis 缓存。
    /// </summary>
    /// <param name="key">Hash 键。</param>
    /// <param name="field">Hash 字段名。</param>
    /// <returns>不返回结果，直接抛出异常。</returns>
    public Task<bool> HSetRemoveAsync(string key, string field)
    {
        throw new NotSupportedException("内存缓存不支持 Hash 字段删除操作：Hash 键值对以整体存储，无法原子删除单个字段，请切换到 Redis 缓存。");
    }

    private static MemoryCacheEntryOptions? BuildOptions(int expiration)
    {
        if (expiration < 0)
        {
            return null;
        }

        return new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(expiration)
        };
    }

    private static void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("缓存 key 不能为空。", nameof(key));
        }
    }
}