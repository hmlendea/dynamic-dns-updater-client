using System.Net.Http;
using System.Threading.Tasks;

using NuciAPI.Client;
using NuciAPI.Requests;
using NuciAPI.Responses;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal static class ApiRequestSender
    {
        internal static Task<NuciApiResponse> SendAsync<TRequest, TResponse>(
            string baseUrl,
            HttpMethod method,
            TRequest request,
            string endpoint)
                where TRequest : NuciApiRequest
                where TResponse : NuciApiResponse
            => SendAsync<TRequest, TResponse>(baseUrl, method, request, null, endpoint);

        internal static async Task<NuciApiResponse> SendAsync<TRequest, TResponse>(
            string baseUrl,
            HttpMethod method,
            TRequest request,
            NuciApiRequestAuthorisationInfo? authorisationInfo,
            string endpoint)
                where TRequest : NuciApiRequest
                where TResponse : NuciApiResponse
        {
            using NuciApiClient client = new(baseUrl);

            return await client.SendRequestAsync<TRequest, TResponse>(
                method,
                request,
                authorisationInfo,
                endpoint);
        }
    }
}
