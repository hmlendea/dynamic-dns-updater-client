using System;
using System.Collections.Generic;

using NuciLog.Core;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class RecordingLogger : Logger
    {
        readonly List<RecordedLogEntry> entries = [];

        internal IReadOnlyList<RecordedLogEntry> Entries
        {
            get
            {
                lock (entries)
                {
                    return entries.ToArray();
                }
            }
        }

        protected override void WriteLog(LogLevel level, Func<string> logMessage)
        {
            RecordedLogEntry entry = new(level, logMessage());

            lock (entries)
            {
                entries.Add(entry);
            }
        }
    }
}