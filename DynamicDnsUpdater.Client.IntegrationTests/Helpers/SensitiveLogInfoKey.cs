using NuciLog.Core;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class SensitiveLogInfoKey : LogInfoKey
    {
        internal SensitiveLogInfoKey(string name) : base(name, isSensitive: true) { }
    }
}
