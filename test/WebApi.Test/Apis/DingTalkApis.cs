using System.Threading.Tasks;
using Easy.Common.Core;

namespace WebApi.Test.Apis
{
    public class DingTalkApis : BaseApi
    {
        private DingTalkClient _dingTalkClient = new DingTalkClient("src", "accessToken");

        public async Task Get()
        {
            await _dingTalkClient.SendTextMsgAsync("测试消息");
        }
    }
}
