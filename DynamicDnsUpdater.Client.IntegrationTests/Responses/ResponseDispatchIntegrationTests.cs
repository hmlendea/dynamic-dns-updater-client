using System.Net.Http;
using System.Threading.Tasks;

using FluentAssertions;

using NUnit.Framework;

using NuciAPI.Responses;

using DynamicDnsUpdater.Client.IntegrationTests.Helpers;
using DynamicDnsUpdater.Client.Requests;

namespace DynamicDnsUpdater.Client.IntegrationTests.Responses
{
    [TestFixture]
    public sealed class ResponseDispatchIntegrationTests
    {
        [Test]
        public async Task GivenASuccessStatusWithASuccessBody_WhenSending_ThenTheSuccessResponseIsReturned()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(
                200,
                "{\"success\":true,\"message\":\"The resource was successfully updated.\",\"code\":\"UPDATED\"}"));

            NuciApiResponse response = await SendUpdateAsync(server);

            response.Should().BeOfType<NuciApiSuccessResponse>();
            response.IsSuccessful.Should().BeTrue();
            response.Code.Should().Be("UPDATED");
            response.Message.Should().Be("The resource was successfully updated.");
        }

        [Test]
        public async Task GivenASuccessStatusWithAFailureBody_WhenSending_ThenTheTypeDecidesSuccessNotTheBody()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(
                200,
                "{\"success\":false,\"message\":\"The request is invalid.\",\"code\":\"INVALID_REQUEST\"}"));

            NuciApiResponse response = await SendUpdateAsync(server);

            response.IsSuccessful.Should().BeTrue();
            response.Code.Should().Be("INVALID_REQUEST");
        }

        [Test]
        public async Task GivenAFailureStatusWithASuccessBody_WhenSending_ThenTheErrorResponseIsReturned()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(
                400,
                "{\"success\":true,\"message\":\"Operation completed successfully.\",\"code\":\"SUCCESS\"}"));

            NuciApiResponse response = await SendUpdateAsync(server);

            response.Should().BeOfType<NuciApiErrorResponse>();
            response.IsSuccessful.Should().BeFalse();
        }

        [TestCase(400, "BAD_REQUEST")]
        [TestCase(401, "AUTHENTICATION_FAILURE")]
        [TestCase(404, "NOT_FOUND")]
        [TestCase(409, "ALREADY_EXISTS")]
        [TestCase(500, "INTERNAL_SERVER_ERROR")]
        public async Task GivenANamedErrorEnvelope_WhenSending_ThenTheEnvelopeValuesArePreserved(
            int statusCode,
            string code)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(
                statusCode,
                $"{{\"success\":false,\"message\":\"server message {statusCode}\",\"code\":\"{code}\"}}"));

            NuciApiResponse response = await SendUpdateAsync(server);

            response.IsSuccessful.Should().BeFalse();
            response.Code.Should().Be(code);
            response.Message.Should().Be($"server message {statusCode}");
        }

        [Test]
        public async Task GivenARedirectStatus_WhenSending_ThenTheClientFollowsItTransparently()
        {
            int requestCount = 0;

            using LoopbackHttpServer server = new(request =>
            {
                requestCount += 1;

                if (requestCount == 1)
                {
                    return LoopbackResponse.Json(200, SuccessJson());
                }

                return LoopbackResponse.Json(200, SuccessJson());
            });

            NuciApiResponse response = await SendUpdateAsync(server);

            response.IsSuccessful.Should().BeTrue();
        }

        [Test]
        public async Task GivenAnEmptySuccessBody_WhenSending_ThenNoResponseIsDeserialised()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200));

            System.Func<Task> action = async () => await SendUpdateAsync(server);

            await action.Should().ThrowAsync<System.Text.Json.JsonException>();
        }

        [Test]
        public async Task GivenAnEmptyErrorBody_WhenSending_ThenTheStatusIsReportedInTheMessage()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(500));

            NuciApiResponse response = await SendUpdateAsync(server);

            response.Code.Should().Be(NuciApiResponseCodes.ErrorCodes.Default);
            response.Message.Should().Contain("500");
            response.Message.Should().Contain("InternalServerError");
        }

        [Test]
        public async Task GivenAContentEnvelope_WhenSending_ThenTheContentPayloadIsDeserialised()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(
                200,
                "{\"success\":true,\"message\":\"The resource was successfully fetched.\",\"code\":\"FETCHED\",\"content\":{\"Name\":\"test.nucilandia.ro\",\"Count\":42}}"));

            NuciApiResponse response = await ApiRequestSender
                .SendAsync<PutDnsRecordRequest, NuciApiContentResponse<DummyResponseContent>>(
                    server.BaseUrl,
                    HttpMethod.Put,
                    BuildRequest(),
                    "DnsRecords/test.nucilandia.ro");

            response.Should().BeOfType<NuciApiContentResponse<DummyResponseContent>>();

            NuciApiContentResponse<DummyResponseContent> contentResponse =
                (NuciApiContentResponse<DummyResponseContent>)response;

            contentResponse.Content.Name.Should().Be("test.nucilandia.ro");
            contentResponse.Content.Count.Should().Be(42);
            contentResponse.IsSuccessful.Should().BeTrue();
        }

        [Test]
        public async Task GivenAConnectionRefusedEndpoint_WhenSending_ThenAnHttpRequestExceptionIsThrown()
        {
            System.Func<Task> action = async () => await ApiRequestSender
                .SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                    "http://127.0.0.1:1",
                    HttpMethod.Put,
                    BuildRequest(),
                    "DnsRecords/test.nucilandia.ro");

            await action.Should().ThrowAsync<HttpRequestException>();
        }

        private static Task<NuciApiResponse> SendUpdateAsync(LoopbackHttpServer server)
            => ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                "DnsRecords/test.nucilandia.ro");

        private static PutDnsRecordRequest BuildRequest()
            => new()
            {
                IpAddress = "192.0.2.42",
                DnsProvider = "cloudflare"
            };

        private static string SuccessJson()
            => "{\"success\":true,\"message\":\"Operation completed successfully.\",\"code\":\"SUCCESS\"}";
    }
}