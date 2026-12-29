/*using Microsoft.Extensions.DependencyInjection;
using WBC66.WeiXin.Core;

namespace UnitTest
{
    [TestClass]
    public class WeiXinTest : BaseUnitTest
    {
        private readonly IWeiXinExtensions _weiXinExtensions = ServiceProvider.GetRequiredService<IWeiXinExtensions>();

        /// <summary>
        /// 测试获取AccessToken方法
        /// </summary>
        [TestMethod]
        public void TestGetAccessToken()
        {
            var result = _weiXinExtensions.GetAccessToken();
            Assert.IsNotNull(result);
        }

        /// <summary>
        /// 测试获取微信信息方法
        /// </summary>
        [TestMethod]
        public void TestGetWeiXinInfo()
        {
            var result = _weiXinExtensions.GetWeiXinInfo(null);
            Assert.IsNotNull(result);
        }

        /// <summary>
        /// 测试扫码获取微信信息方法
        /// </summary>
        [TestMethod]
        public void TestGetWeiXinInfoByCode()
        {
            var result = _weiXinExtensions.GetWeiXinInfoByCode("test_openId", null);
            Assert.IsNotNull(result);
        }

        /// <summary>
        /// 测试获取授权地址方法
        /// </summary>
        [TestMethod]
        public void TestGetAuthorizeUrl()
        {
            var result = _weiXinExtensions.GetAuthorizeUrl("https://example.com/redirect");
            Assert.IsNotNull(result);
        }

        /// <summary>
        /// 测试创建菜单方法
        /// </summary>
        [TestMethod]
        public void TestCreateMenu()
        {
            var result = _weiXinExtensions.CreateMenu("{\"button\":[{\"type\":\"click\",\"name\":\"今日歌曲\",\"key\":\"V1001_TODAY_MUSIC\"}]}", null);
            Assert.IsNotNull(result);
        }

        /// <summary>
        /// 测试查询菜单方法
        /// </summary>
        [TestMethod]
        public void TestGetMenu()
        {
            var result = _weiXinExtensions.GetMenu(null);
            Assert.IsNotNull(result);
        }

        /// <summary>
        /// 测试获取自定义菜单配置方法
        /// </summary>
        [TestMethod]
        public void TestGetCurrentSelfMenuInfo()
        {
            var result = _weiXinExtensions.GetCurrentSelfMenuInfo(null);
            Assert.IsNotNull(result);
        }

        /// <summary>
        /// 测试解析文本消息方法
        /// </summary>
        [TestMethod]
        public void TestGetTextMessage()
        {
            var result = _weiXinExtensions.GetTextMessage("<xml><ToUserName><![CDATA[toUser]]></ToUserName><FromUserName><![CDATA[fromUser]]></FromUserName><CreateTime>1348831860</CreateTime><MsgType><![CDATA[text]]></MsgType><Content><![CDATA[this is a test]]></Content><MsgId>1234567890123456</MsgId></xml>");
            Assert.IsNotNull(result);
        }
    }
}*/