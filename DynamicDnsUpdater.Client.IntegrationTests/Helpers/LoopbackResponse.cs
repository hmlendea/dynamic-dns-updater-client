namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class LoopbackResponse
    {
        internal LoopbackResponse(int statusCode, string contentType, string body)
        {
            StatusCode = statusCode;
            ContentType = contentType;
            Body = body;
        }

        internal int StatusCode { get; }

        internal string ContentType { get; }

        internal string Body { get; }

        internal static LoopbackResponse Json(int statusCode)
            => new(statusCode, "application/json", string.Empty);

        internal static LoopbackResponse Json(int statusCode, string body)
            => new(statusCode, "application/json", body);

        internal static LoopbackResponse PlainText(int statusCode, string body)
            => new(statusCode, "text/plain", body);
    }
}
