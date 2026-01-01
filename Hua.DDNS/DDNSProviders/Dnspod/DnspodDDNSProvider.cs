using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Hua.DDNS.Common.Config.Options;
using Hua.DDNS.Models;
using Microsoft.Extensions.Options;
using TencentCloud.Common.Profile;
using TencentCloud.Common;
using TencentCloud.Dnspod.V20210323;
using System.Net;
using TencentCloud.Dnspod.V20210323.Models;
using Newtonsoft.Json.Linq;

namespace Hua.DDNS.DDNSProviders.Dnspod
{

    /// <summary>
    /// DdnsProvider for Dnspod
    /// <remarks></remarks>
    /// </summary>
    public class DnspodDdnsProvider : IDdnsProvider
    {

        private readonly DnspodClient _client;
        private readonly TencentCloudOption _tencentCloudOption;
        private readonly DdnsOption _ddnsOption;
        private readonly IMapper _mapper;

        public DnspodDdnsProvider(IMapper mapper, IOptions<TencentCloudOption> tencentCloudOption, IOptions<DdnsOption> ddnsOption)
        {
            _mapper = mapper;
            _tencentCloudOption = tencentCloudOption.Value;
            _ddnsOption = ddnsOption.Value;

            _client = new DnspodClient(
                new Credential { SecretId = _tencentCloudOption.SecretId, SecretKey = _tencentCloudOption.SecretKey },
                "",
                new ClientProfile()
                {
                    HttpProfile = new HttpProfile { Endpoint = _tencentCloudOption.Dnspod.Endpoint }
                });
        }

        public async Task<IEnumerable<DnsRecord>?> GetRecordListAsync()
        {
            var recordList = (await _client.DescribeRecordList(new DescribeRecordListRequest() { Domain = _ddnsOption.Domain })).RecordList;

            return _mapper.Map<IEnumerable<DnsRecord>>(recordList);
        }

        public async Task<DnsRecord> CreateDnsRecordAsync(DnsRecord record)
        {
            var response =  await _client.CreateRecord(new CreateRecordRequest()
            {
                Domain = _ddnsOption.Domain,
                Value = record.Ip,
                RecordLine = "默认",
                RecordType = record.RecordType,
                TTL = Convert.ToUInt32(record.TTL),
            });
            return record;
        }

        public async Task<IEnumerable<DnsRecord>> ModifyRecordListAsync(string newIp, IEnumerable<DnsRecord> records)
        {
            var rep =  await _client.ModifyRecordBatch(new ModifyRecordBatchRequest()
            {
                RecordIdList = records.Select(m => (ulong?)Convert.ToUInt64(m.Id)).ToArray(),
                Change = "value",
                ChangeTo = newIp
            });
            return records;
        }
    }
}
