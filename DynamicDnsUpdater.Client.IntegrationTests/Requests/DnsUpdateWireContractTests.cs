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
    public sealed class DnsUpdateWireContractTests
    {
        [TestCase("test.nucilandia.ro")]
        [TestCase("nucilandia.ro")]
        [TestCase("sub.test.nucilandia.ro")]
        [TestCase("TEST.NUCILANDIA.RO")]
        [TestCase("test.nucilandia.ro.")]
        [TestCase("a-b.example")]
        [TestCase("xn--bcher-kva.example")]
        [TestCase("_service._tcp.example")]
        public async Task GivenADomainName_WhenSendingUpdate_ThenTheDomainIsAppendedToTheRecordPath(
            string domainName)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, domainName, "cloudflare");

            server.LastRequest.Method.Should().Be("PUT");
            server.LastRequest.Target.Should().Be($"/DnsRecords/{domainName}");
        }

        [Test]
        public async Task GivenADomainWithAPathSeparator_WhenSendingUpdate_ThenTheSeparatorExtendsThePath()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "test.example/extra", "cloudflare");

            server.LastRequest.Target.Should().Be("/DnsRecords/test.example/extra");
        }

        [Test]
        public async Task GivenADomainWithAQueryDelimiter_WhenSendingUpdate_ThenTheQueryIsInterpretedByTheServer()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "test.example?token=abc", "cloudflare");

            server.LastRequest.Target.Should().Be("/DnsRecords/test.example?token=abc");
        }

        [TestCase("192.0.2.42", "cloudflare")]
        [TestCase("198.51.100.8", "route53")]
        [TestCase("203.0.113.16", "Cloudflare")]
        [TestCase("0.0.0.0", "provider_name")]
        [TestCase("255.255.255.255", "Grumpy Cat")]
        [TestCase("", "")]
        public async Task GivenAnAddressAndProvider_WhenSendingUpdate_ThenTheBodyContainsOnlyTheWireFields(
            string ipAddress,
            string providerName)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "test.nucilandia.ro", providerName, ipAddress);

            using JsonDocument document = JsonDocument.Parse(server.LastRequest.Body);
            JsonElement root = document.RootElement;

            root.GetProperty("ip").GetString().Should().Be(ipAddress);
            root.GetProperty("provider").GetString().Should().Be(providerName);
            root.EnumerateObject().Should().HaveCount(2);
        }

        [Test]
        public async Task GivenUnicodeValues_WhenSendingUpdate_ThenTheBodyPreservesThemAsUtf8Json()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "test.nucilandia.ro", "furnizor-ș");

            using JsonDocument document = JsonDocument.Parse(server.LastRequest.Body);

            document.RootElement.GetProperty("provider").GetString().Should().Be("furnizor-ș");
            server.LastRequest.Headers["Content-Type"].Should().Be("application/json; charset=utf-8");
        }

        [TestCase("dummy-token")]
        [TestCase("token-with-symbols_-.~")]
        public async Task GivenABearerToken_WhenSendingUpdate_ThenAnAuthorizationHeaderIsAttached(
            string bearerToken)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "test.nucilandia.ro", "cloudflare", "192.0.2.42", bearerToken);

            server.LastRequest.Headers["Authorization"].Should().Be($"Bearer {bearerToken}");
        }

        [TestCase("")]
        [TestCase(null)]
        public async Task GivenAnEmptyBearerToken_WhenSendingUpdate_ThenNoAuthorizationHeaderIsAttached(
            string? bearerToken)
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "test.nucilandia.ro", "cloudflare", "192.0.2.42", bearerToken);

            server.LastRequest.Headers.Should().NotContainKey("Authorization");
        }

        [Test]
        public async Task GivenExplicitClientId_WhenSendingUpdate_ThenTheEscapedClientIdIsAttached()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                BuildAuthorisation("dummy-token", "DynamicDnsUpdater.Client.Testy McTestface"),
                RecordPath);

            server.LastRequest.Headers["X-Client-ID"].Should().Be("DynamicDnsUpdater.Client.Testy%20McTestface");
        }

        [Test]
        public async Task GivenNoClientId_WhenSendingUpdate_ThenAClientIdentityHeaderIsAttached()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                BuildAuthorisation("dummy-token", null),
                RecordPath);

            server.LastRequest.Headers["X-Client-ID"].Should().NotBeNullOrWhiteSpace();
        }

        [Test]
        public async Task GivenTwoUpdates_WhenSending_ThenEachRequestCarriesADistinctRequestId()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "one.example", "cloudflare");
            await SendUpdateAsync(server, "two.example", "cloudflare");

            server.Requests.Should().HaveCount(2);
            server.Requests[0].Headers["X-Request-ID"].Should()
                .NotBe(server.Requests[1].Headers["X-Request-ID"]);
            server.Requests[0].Headers["X-Request-ID"].Should()
                .MatchRegex("^[0-9A-F-]{36}$");
        }

        [Test]
        public async Task GivenAnHmacSharedSecret_WhenSendingUpdate_ThenAnHmacHeaderIsAttached()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));
            NuciApiRequestAuthorisationInfo authorisation = new()
            {
                BearerToken = "dummy-token",
                ClientId = "DynamicDnsUpdater.Client.Testy McTestface",
                HmacSharedSecretKey = "dummy-shared-secret"
            };

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(),
                authorisation,
                RecordPath);

            server.LastRequest.Headers.Should().ContainKey("X-HMAC");
        }

        [Test]
        public async Task GivenNoHmacSharedSecret_WhenSendingUpdate_ThenNoHmacHeaderIsAttached()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));

            await SendUpdateAsync(server, "test.nucilandia.ro", "cloudflare");

            server.LastRequest.Headers.Should().NotContainKey("X-HMAC");
        }

        [Test]
        public async Task GivenAnInheritedHmacToken_WhenSendingUpdate_ThenItIsNotSerialisedIntoTheBody()
        {
            using LoopbackHttpServer server = new(_ => LoopbackResponse.Json(200, SuccessJson()));
            PutDnsRecordRequest request = BuildRequest();
            request.HmacToken = "should-never-be-sent";

            await ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                request,
                BuildAuthorisation("dummy-token", "DynamicDnsUpdater.Client.Testy McTestface"),
                RecordPath);

            server.LastRequest.Body.Should().NotContain("should-never-be-sent");
            server.LastRequest.Body.Should().NotContain("hmacToken");
        }

        private static Task SendUpdateAsync(
            LoopbackHttpServer server,
            string domainName,
            string providerName)
            => SendUpdateAsync(server, domainName, providerName, "192.0.2.42");

        private static Task SendUpdateAsync(
            LoopbackHttpServer server,
            string domainName,
            string providerName,
            string ipAddress)
            => SendUpdateAsync(server, domainName, providerName, ipAddress, "dummy-token");

        private static Task SendUpdateAsync(
            LoopbackHttpServer server,
            string domainName,
            string providerName,
            string ipAddress,
            string? bearerToken)
            => ApiRequestSender.SendAsync<PutDnsRecordRequest, NuciApiSuccessResponse>(
                server.BaseUrl,
                HttpMethod.Put,
                BuildRequest(ipAddress, providerName),
                BuildAuthorisation(bearerToken, "DynamicDnsUpdater.Client.Testy McTestface"),
                $"DnsRecords/{domainName}");

        private static string RecordPath => "DnsRecords/test.nucilandia.ro";

        private static PutDnsRecordRequest BuildRequest()
            => BuildRequest("192.0.2.42", "cloudflare");

        private static PutDnsRecordRequest BuildRequest(string ipAddress, string providerName)
            => new()
            {
                IpAddress = ipAddress,
                DnsProvider = providerName
            };

        private static NuciApiRequestAuthorisationInfo BuildAuthorisation(
            string? bearerToken,
            string? clientId)
            => new()
            {
                BearerToken = bearerToken!,
                ClientId = clientId!
            };

        private static string SuccessJson()
            => "{\"success\":true,\"message\":\"Operation completed successfully.\",\"code\":\"SUCCESS\"}";
    }
}