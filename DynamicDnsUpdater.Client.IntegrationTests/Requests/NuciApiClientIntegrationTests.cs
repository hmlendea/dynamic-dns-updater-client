using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

using FluentAssertions;

using NUnit.Framework;

using NuciAPI.Client;
using NuciAPI.Responses;

using DynamicDnsUpdater.Client.IntegrationTests.Helpers;
using DynamicDnsUpdater.Client.Requests;

namespace DynamicDnsUpdater.Client.IntegrationTests.Requests
{
    [TestFixture]
    public sealed class NuciApiClientIntegrationTests
    {
        [TestCase(200, true)]
        [TestCase(201, true)]
        [TestCase(202, true)]
        [TestCase(299, true)]
        [TestCase(400, false)]
        [TestCase(401, false)]
        [TestCase(404, false)]
        [TestCase(409, false)]
        [TestCase(500, false)]
        public async Task GivenHttpStatus_WhenSendingPut_ThenResponseSuccessFlagMatchesStatus(
            int statusCode,
            bool expectedSuccess)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(statusCode, ResponseJson(statusCode)));
            PutDnsRecordRequest request = BuildRequest();

            NuciApiResponse response = await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                request,
                "DnsRecords/test.nucilandia.ro");

            response.IsSuccessful.Should().Be(expectedSuccess);
            server.Requests.Should().ContainSingle();
        }

        [TestCase("http://127.0.0.1/api", "DnsRecords/test.nucilandia.ro", "/api/DnsRecords/test.nucilandia.ro")]
        [TestCase("http://127.0.0.1/api/", "DnsRecords/test.nucilandia.ro", "/api/DnsRecords/test.nucilandia.ro")]
        [TestCase("http://127.0.0.1/api", "/DnsRecords/test.nucilandia.ro", "/api/DnsRecords/test.nucilandia.ro")]
        [TestCase("http://127.0.0.1/api/", "/DnsRecords/test.nucilandia.ro", "/api//DnsRecords/test.nucilandia.ro")]
        public async Task GivenBaseUrlAndEndpoint_WhenSendingPut_ThenUrlBoundariesAreJoinedAsConfigured(
            string baseUrl,
            string endpoint,
            string expectedPath)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));
            string actualBaseUrl = server.BaseUrl + new Uri(baseUrl).AbsolutePath;

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                actualBaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                endpoint);

            server.LastRequest.Target.Should().Be(expectedPath);
        }

        [Test]
        public async Task GivenPutRequest_WhenSending_ThenMethodPathAndJsonBodyAreSent()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                "DnsRecords/test.nucilandia.ro");

            LoopbackRequest request = server.LastRequest;
            using JsonDocument document = JsonDocument.Parse(request.Body);

            request.Method.Should().Be("PUT");
            request.Target.Should().Be("/DnsRecords/test.nucilandia.ro");
            document.RootElement.GetProperty("ip").GetString().Should().Be("192.0.2.42");
            document.RootElement.GetProperty("provider").GetString().Should().Be("cloudflare");
            document.RootElement.EnumerateObject().Should().HaveCount(2);
            request.Headers["Content-Type"].Should().StartWith("application/json");
        }

        [Test]
        public async Task GivenAuthorisationInfo_WhenSendingPut_ThenBearerAndClientHeadersAreSent()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));
            NuciApiRequestAuthorisationInfo authorisation = new()
            {
                BearerToken = "dummy-token",
                ClientId = "DynamicDnsUpdater.Client.Testy McTestface"
            };

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                authorisation,
                "DnsRecords/test.nucilandia.ro");

            LoopbackRequest request = server.LastRequest;
            request.Headers["Authorization"].Should().Be("Bearer dummy-token");
            request.Headers["X-Client-ID"].Should().Be("DynamicDnsUpdater.Client.Testy%20McTestface");
            request.Headers.Should().ContainKey("X-Request-ID");
            request.Headers.Should().ContainKey("X-Timestamp");
        }

        [TestCase(400, "BAD_REQUEST", "The request is invalid.")]
        [TestCase(401, "UNAUTHORISED", "You do not have the required permission to perform this action.")]
        [TestCase(404, "NOT_FOUND", "The requested resource was not found.")]
        [TestCase(500, "INTERNAL_SERVER_ERROR", "An internal server error has occurred.")]
        public async Task GivenErrorEnvelope_WhenSendingPut_ThenCodeAndMessageAreDeserialised(
            int statusCode,
            string code,
            string message)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(
                statusCode,
                $"{{\"success\":false,\"message\":{JsonSerializer.Serialize(message)},\"code\":{JsonSerializer.Serialize(code)}}}"));

            NuciApiResponse response = await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                "DnsRecords/test.nucilandia.ro");

            response.IsSuccessful.Should().BeFalse();
            response.Code.Should().Be(code);
            response.Message.Should().Be(message);
        }

        [Test]
        public async Task GivenEmptyErrorBody_WhenSendingPut_ThenDefaultErrorResponseContainsStatus()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(404));

            NuciApiResponse response = await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                "DnsRecords/test.nucilandia.ro");

            response.IsSuccessful.Should().BeFalse();
            response.Code.Should().Be("ERROR");
            response.Message.Should().Contain("404");
        }

        [Test]
        public async Task GivenMalformedSuccessBody_WhenSendingPut_ThenJsonExceptionIsRaised()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, "{\"success\":true,"));

            Func<Task> action = async () => await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                "DnsRecords/test.nucilandia.ro");

            await action.Should().ThrowAsync<JsonException>();
        }

        [Test]
        public async Task GivenNonJsonSuccessBody_WhenSendingPut_ThenJsonExceptionIsRaised()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.PlainText(200, "not-json"));

            Func<Task> action = async () => await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                "DnsRecords/test.nucilandia.ro");

            await action.Should().ThrowAsync<JsonException>();
        }

        [Test]
        public async Task GivenErrorJsonWithUnknownFields_WhenSendingPut_ThenKnownFieldsRemainAvailable()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(
                400,
                "{\"success\":false,\"message\":\"invalid\",\"code\":\"BAD_REQUEST\",\"extra\":42}"));

            NuciApiResponse response = await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                "DnsRecords/test.nucilandia.ro");

            response.Code.Should().Be("BAD_REQUEST");
            response.Message.Should().Be("invalid");
        }

        [Test]
        public async Task GivenMultipleRequests_WhenSendingPut_ThenEachRequestReachesTheServer()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest("192.0.2.42", "cloudflare"),
                "DnsRecords/one.example");
            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest("198.51.100.8", "route53"),
                "DnsRecords/two.example");

            server.Requests.Should().HaveCount(2);
            server.Requests[0].Target.Should().Be("/DnsRecords/one.example");
            server.Requests[1].Target.Should().Be("/DnsRecords/two.example");
        }

        [Test]
        public async Task GivenNonPutMethod_WhenSendingRequest_ThenRequestValuesArePlacedInQueryString()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await ApiRequestSender.SendAsync<QueryProbeRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Get,
                new QueryProbeRequest { IpAddress = "192.0.2.42", Provider = "cloudflare" },
                "DnsRecords");

            server.LastRequest.Target.Should().Contain("/DnsRecords?");
            server.LastRequest.Target.Should().Contain("ip=192.0.2.42");
            server.LastRequest.Target.Should().Contain("provider=cloudflare");
            server.LastRequest.Body.Should().BeEmpty();
        }

        private static PutDnsRecordRequest BuildRequest()
            => BuildRequest("192.0.2.42", "cloudflare");

        private static PutDnsRecordRequest BuildRequest(string ipAddress, string provider)
            => new()
            {
                IpAddress = ipAddress,
                DnsProvider = provider,
                HmacToken = "dummy-token-not-for-transmission"
            };

        private static string SuccessJson()
            => "{\"success\":true,\"message\":\"Operation completed successfully.\",\"code\":\"SUCCESS\"}";

        private static string ResponseJson(int statusCode)
        {
            if (statusCode < 300)
            {
                return SuccessJson();
            }

            return "{\"success\":false,\"message\":\"invalid\",\"code\":\"ERROR\"}";
        }
    }
}
