using Easy.SqlSugar.Core;
using Microsoft.Extensions.DependencyInjection;
using SqlSugar;

namespace UnitTest
{
    /// <summary>
    /// 默认时间字段自动赋值测试（使用 journal 库中已存在的 test_date 表）
    /// </summary>
    [TestClass]
    public class TimeFieldTest : BaseUnitTest
    {
        /// <summary>
        /// test_date 表的仓储
        /// </summary>
        private readonly IBaseSqlSugarRepository<TestDate> _repository = ServiceProvider.GetRequiredService<IBaseSqlSugarRepository<TestDate>>();

        /// <summary>
        /// test_date 表实体，对应表结构：
        /// Id bigint, Name varchar(100), CreateDate datetime, ModifyDate datetime
        /// </summary>
        [SugarTable("test_date")]
        public class TestDate
        {
            /// <summary>
            /// 主键（表未建主键约束，这里标记为主键用于生成更新条件）
            /// </summary>
            [SugarColumn(ColumnName = "Id", IsPrimaryKey = true)]
            public long Id { get; set; }

            /// <summary>
            /// 名称
            /// </summary>
            [SugarColumn(ColumnName = "Name")]
            public string Name { get; set; } = string.Empty;

            /// <summary>
            /// 创建时间（命中默认识别字段 createdate）
            /// </summary>
            [SugarColumn(ColumnName = "CreateDate")]
            public DateTime? CreateDate { get; set; }

            /// <summary>
            /// 修改时间（命中默认识别字段 modifydate）
            /// </summary>
            [SugarColumn(ColumnName = "ModifyDate")]
            public DateTime? ModifyDate { get; set; }
        }

        /// <summary>
        /// 断言时间落在起始时间与结束时间之间（允许 2 秒误差，兼容 MySQL datetime 秒级精度）
        /// </summary>
        /// <param name="actual"></param>
        /// <param name="start"></param>
        /// <param name="end"></param>
        private static void AssertBetween(DateTime actual, DateTime start, DateTime end)
        {
            Assert.IsTrue(actual >= start.AddSeconds(-2) && actual <= end.AddSeconds(2), $"时间 {actual:O} 不在 [{start:O}, {end:O}] 范围内");
        }

        /// <summary>
        /// 验证新增时创建时间、修改时间自动赋值，更新时刷新修改时间且保持创建时间不变
        /// </summary>
        [TestMethod]
        public void InsertAndUpdate_AutoFillTimeFields()
        {
            // 表没有自增主键，手动指定唯一 Id，测试结束后清理
            var id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            try
            {
                // 1. 新增：创建时间和修改时间都应自动赋值
                var entity = new TestDate
                {
                    Id = id,
                    Name = "时间字段测试-新增"
                };
                var beforeInsert = DateTime.Now;
                var insertCount = _repository.Insert(entity, null);
                var afterInsert = DateTime.Now;

                Assert.AreEqual(1, insertCount, "新增应影响 1 行");
                var inserted = _repository.GetSingle(x => x.Id == id);
                Assert.IsNotNull(inserted, "新增后应能查询到记录");
                Assert.IsNotNull(inserted.CreateDate, "新增时创建时间应自动赋值");
                Assert.IsNotNull(inserted.ModifyDate, "新增时修改时间应自动赋值");
                AssertBetween(inserted.CreateDate.Value, beforeInsert, afterInsert);
                AssertBetween(inserted.ModifyDate.Value, beforeInsert, afterInsert);

                // 等待超过 1 秒，确保秒级精度下更新时间与创建时间可区分
                Thread.Sleep(1100);

                // 2. 更新：修改时间应刷新，创建时间应保持不变
                entity.Name = "时间字段测试-更新";
                var beforeUpdate = DateTime.Now;
                var isUpdated = _repository.Update(entity);
                var afterUpdate = DateTime.Now;

                Assert.IsTrue(isUpdated, "更新应成功");
                var updated = _repository.GetSingle(x => x.Id == id);
                Assert.IsNotNull(updated, "更新后应能查询到记录");
                Assert.AreEqual("时间字段测试-更新", updated.Name);
                Assert.AreEqual(inserted.CreateDate, updated.CreateDate, "更新时创建时间不应被修改");
                Assert.IsNotNull(updated.ModifyDate, "更新时修改时间应自动刷新");
                AssertBetween(updated.ModifyDate.Value, beforeUpdate, afterUpdate);
                Assert.IsTrue(updated.ModifyDate.Value > inserted.ModifyDate.Value, "更新后的修改时间应晚于新增时的时间");
            }
            finally
            {
                // 清理测试数据，避免污染 test_date 表
                //_repository.Delete(x => x.Id == id);
            }
        }
    }
}
