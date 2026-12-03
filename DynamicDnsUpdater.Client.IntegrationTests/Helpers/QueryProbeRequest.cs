using System.Text.Json.Serialization;

using NuciAPI.Requests;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class QueryProbeRequest : NuciApiRequest
    {
        [JsonPropertyName("ip")]
        public string IpAddress { get; set; } = string.Empty;

        [JsonPropertyName("provider")]
        public string Provider { get; set; } = string.Empty;
    }
}
