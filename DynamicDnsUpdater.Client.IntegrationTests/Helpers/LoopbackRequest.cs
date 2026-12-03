using System;
using System.Collections.Generic;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class LoopbackRequest
    {
        internal LoopbackRequest(
            string method,
            string target,
            IDictionary<string, string> headers,
            string body)
        {
            Method = method;
            Target = target;
            Headers = new Dictionary<string, string>(headers, StringComparer.OrdinalIgnoreCase);
            Body = body;
        }

        internal string Method { get; }

        internal string Target { get; }

        internal IReadOnlyDictionary<string, string> Headers { get; }

        internal string Body { get; }
    }
}
