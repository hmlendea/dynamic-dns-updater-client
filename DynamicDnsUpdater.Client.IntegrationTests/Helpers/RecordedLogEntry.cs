using NuciLog.Core;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class RecordedLogEntry
    {
        internal RecordedLogEntry(LogLevel level, string message)
        {
            Level = level;
            Message = message;
        }

        internal LogLevel Level { get; }

        internal string Message { get; }
    }
}