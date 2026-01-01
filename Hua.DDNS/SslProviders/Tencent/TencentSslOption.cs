using Hua.DDNS.Common.Config.Options;

namespace Hua.DDNS.SslProviders.Tencent
{
    public class TencentSslOption
    {
        public string SecretId { get; set; }
        public string SecretKey { get; set; }
        public string Region { get; set; }
    }
}
