namespace Hua.DDNS.SslProviders
{
    public interface ISslDownloadProvider
    {
        Task<List<SslCertificate>> GetCertificatesAsync();
        Task<bool> DownloadCertificateAsync(string certificateId, string savePath, string fileName);
    }

    public class SslCertificate
    {
        public string CertificateId { get; set; }
        public string Domain { get; set; }
        public string Alias { get; set; }
        public DateTime CertBeginTime { get; set; }
        public DateTime CertEndTime { get; set; }
        public int Status { get; set; }
        public string StatusMsg { get; set; }
    }
}
