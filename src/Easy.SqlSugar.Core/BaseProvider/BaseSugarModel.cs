using System.ComponentModel.DataAnnotations;
using SqlSugar;

namespace Easy.SqlSugar.Core.BaseProvider;

/// <summary>
/// 实体空基类，用于放置公共特性或联合主键实体
/// </summary>
public class BaseSugarModel
{
}


/// <summary>
/// 带主键的实体基类
/// </summary>
/// <typeparam name="TKey">主键类型</typeparam>
public class BaseSugarModel<TKey> : BaseSugarModel
{
    /// <summary>
    /// 实体主键 自动推断自增
    /// </summary>
    //[SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
    [Key]
    public virtual TKey Id { get; set; }
}

/// <summary>
/// 带审计字段的实体基类，包含创建时间和更新时间
/// </summary>
/// <typeparam name="TKey">主键类型</typeparam>
public class BaseAuditModel<TKey> : BaseSugarModel<TKey>
{
    /// <summary>
    /// 创建时间，插入时自动赋值
    /// </summary>
    [SugarColumn(InsertServerTime = true, IsOnlyIgnoreUpdate = true)]
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 更新时间，插入和更新时自动赋值
    /// </summary>
    [SugarColumn(IsOnlyIgnoreInsert = true, UpdateServerTime = true)]
    public DateTime? UpdateTime { get; set; }
}