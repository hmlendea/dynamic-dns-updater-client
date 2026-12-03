using NuciLog.Core;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class TestLogInfoKey : LogInfoKey
    {
        internal TestLogInfoKey(string name) : base(name) { }
    }
}
