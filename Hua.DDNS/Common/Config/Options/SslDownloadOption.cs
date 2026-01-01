namespace Hua.DDNS.Common.Config.Options
{
    public enum SslPlatformEnum
    {
        Ali = 1,
        Tencent = 2
    }

    public class SslDownloadOption
    {
        public bool Enabled { get; set; }
        public string Corn { get; set; }
        public SslPlatformEnum Platform { get; set; }
        public string SavePath { get; set; }
        public int ExpireDays { get; set; }
        public List<SslDownloadItem> DownloadItems { get; set; }
    }

    public class SslDownloadItem
    {
        public string Domain { get; set; }
        public string FileName { get; set; }
    }
}
