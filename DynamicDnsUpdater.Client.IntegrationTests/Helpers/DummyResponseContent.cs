using NuciAPI.Responses;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class DummyResponseContent : NuciApiResponseContent
    {
        public string Name { get; set; } = string.Empty;

        public int Count { get; set; }
    }
}
