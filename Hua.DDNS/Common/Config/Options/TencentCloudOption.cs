using Hua.DDNS.DDNSProviders.Dnspod;

namespace Hua.DDNS.Common.Config.Options
{
    public class TencentCloudOption
    {
        public string SecretId { get; set; }
        public string SecretKey { get; set; }
        public string Region { get; set; }
        public DnspodOption Dnspod { get; set; }
    }
}
