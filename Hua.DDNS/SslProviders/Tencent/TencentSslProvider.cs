using Hua.DDNS.Common.Config.Options;
using Hua.DDNS.SslProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TencentCloud.Common;
using TencentCloud.Common.Profile;
using TencentCloud.Ssl.V20191205;
using TencentCloud.Ssl.V20191205.Models;
using System.IO.Compression;

namespace Hua.DDNS.SslProviders.Tencent
{
    public class TencentSslProvider : ISslDownloadProvider
    {
        private readonly SslClient _client;
        private readonly TencentCloudOption _tencentCloudOption;
        private readonly ILogger<TencentSslProvider> _logger;

        public TencentSslProvider(
            ILogger<TencentSslProvider> logger,
            IOptions<TencentCloudOption> tencentCloudOption)
        {
            _logger = logger;
            _tencentCloudOption = tencentCloudOption.Value;

            _client = new SslClient(
                new Credential { SecretId = _tencentCloudOption.SecretId, SecretKey = _tencentCloudOption.SecretKey },
                _tencentCloudOption.Region,
                new ClientProfile()
                {
                    HttpProfile = new HttpProfile { Endpoint = "ssl.tencentcloudapi.com" }
                });
        }

        public async Task<List<SslCertificate>> GetCertificatesAsync()
        {
            try
            {
                var request = new DescribeCertificatesRequest
                {
                    Limit = 100,
                    Offset = 0
                };

                var response = await _client.DescribeCertificates(request);
                var certificates = new List<SslCertificate>();

                if (response.Certificates != null)
                {
                    foreach (var cert in response.Certificates)
                    {
                        certificates.Add(new SslCertificate
                        {
                            CertificateId = cert.CertificateId,
                            Domain = cert.Domain,
                            Alias = cert.Alias,
                            CertBeginTime = DateTime.Parse(cert.CertBeginTime),
                            CertEndTime = DateTime.Parse(cert.CertEndTime),
                            Status = (int)(cert.Status ?? 0),
                            StatusMsg = cert.StatusMsg
                        });
                    }
                }

                _logger.LogInformation($"获取到 {certificates.Count} 个腾讯云 SSL 证书");
                return certificates;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取腾讯云 SSL 证书列表失败");
                throw;
            }
        }

        public async Task<bool> DownloadCertificateAsync(string certificateId, string savePath, string fileName)
        {
            string tempZipPath = null;
            string tempExtractPath = null;

            try
            {
                var request = new DownloadCertificateRequest
                {
                    CertificateId = certificateId
                };

                var response = await _client.DownloadCertificate(request);

                if (response == null || string.IsNullOrEmpty(response.Content))
                {
                    _logger.LogError($"证书内容为空: {certificateId}");
                    return false;
                }

                var zipBytes = Convert.FromBase64String(response.Content);

                if (!Directory.Exists(savePath))
                {
                    Directory.CreateDirectory(savePath);
                }

                tempZipPath = Path.Combine(Path.GetTempPath(), $"ssl_{Guid.NewGuid()}.zip");
                await File.WriteAllBytesAsync(tempZipPath, zipBytes);
                _logger.LogInformation($"证书ZIP文件临时保存成功: {tempZipPath}");

                tempExtractPath = Path.Combine(Path.GetTempPath(), $"ssl_extract_{Guid.NewGuid()}");
                ZipFile.ExtractToDirectory(tempZipPath, tempExtractPath);
                _logger.LogInformation($"证书ZIP文件解压成功: {tempExtractPath}");

                var nginxPath = Path.Combine(tempExtractPath, "Nginx");
                if (!Directory.Exists(nginxPath))
                {
                    _logger.LogError($"ZIP文件中未找到Nginx目录");
                    return false;
                }

                var certFiles = Directory.GetFiles(nginxPath, "*.crt");
                var keyFiles = Directory.GetFiles(nginxPath, "*.key");

                if (certFiles.Length == 0 || keyFiles.Length == 0)
                {
                    _logger.LogError($"Nginx目录中未找到证书文件或私钥文件");
                    return false;
                }

                var certFile = certFiles[0];
                var keyFile = keyFiles[0];

                var certFileName = Path.GetFileNameWithoutExtension(fileName);
                var certSavePath = Path.Combine(savePath, $"{certFileName}_bundle.crt");
                var keySavePath = Path.Combine(savePath, $"{certFileName}.key");

                File.Copy(certFile, certSavePath, true);
                File.Copy(keyFile, keySavePath, true);

                _logger.LogInformation($"证书文件保存成功: {certSavePath}");
                _logger.LogInformation($"私钥文件保存成功: {keySavePath}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"下载证书失败: {certificateId}");
                return false;
            }
            finally
            {
                try
                {
                    if (tempExtractPath != null && Directory.Exists(tempExtractPath))
                    {
                        Directory.Delete(tempExtractPath, true);
                        _logger.LogInformation($"清理临时解压目录: {tempExtractPath}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"清理临时解压目录失败: {tempExtractPath}");
                }

                try
                {
                    if (tempZipPath != null && File.Exists(tempZipPath))
                    {
                        File.Delete(tempZipPath);
                        _logger.LogInformation($"清理临时ZIP文件: {tempZipPath}");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"清理临时ZIP文件失败: {tempZipPath}");
                }
            }
        }
    }
}
