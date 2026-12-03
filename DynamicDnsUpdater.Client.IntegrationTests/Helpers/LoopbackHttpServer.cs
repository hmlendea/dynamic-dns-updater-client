using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DynamicDnsUpdater.Client.IntegrationTests.Helpers
{
    internal sealed class LoopbackHttpServer : IDisposable
    {
        readonly TcpListener listener;
        readonly Func<LoopbackRequest, LoopbackResponse> handler;
        readonly CancellationTokenSource cancellation = new();
        readonly Task acceptLoop;
        readonly List<LoopbackRequest> requests = [];

        internal LoopbackHttpServer(Func<LoopbackRequest, LoopbackResponse> handler)
        {
            this.handler = handler;

            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();

            IPEndPoint endpoint = (IPEndPoint)listener.LocalEndpoint;
            BaseUrl = $"http://127.0.0.1:{endpoint.Port.ToString(CultureInfo.InvariantCulture)}";

            acceptLoop = Task.Run(AcceptConnectionsAsync);
        }

        internal string BaseUrl { get; }

        internal IReadOnlyList<LoopbackRequest> Requests
        {
            get
            {
                lock (requests)
                {
                    return requests.ToArray();
                }
            }
        }

        internal LoopbackRequest LastRequest
        {
            get
            {
                lock (requests)
                {
                    return requests[^1];
                }
            }
        }

        public void Dispose()
        {
            cancellation.Cancel();
            listener.Stop();
            acceptLoop.Wait(TimeSpan.FromSeconds(5));
            cancellation.Dispose();
        }

        async Task AcceptConnectionsAsync()
        {
            while (!cancellation.IsCancellationRequested)
            {
                TcpClient client;

                try
                {
                    client = await listener.AcceptTcpClientAsync(cancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException)
                {
                    return;
                }

                _ = Task.Run(() => HandleClientAsync(client));
            }
        }

        async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            {
                NetworkStream stream = client.GetStream();

                LoopbackRequest request = await ReadRequestAsync(stream);

                lock (requests)
                {
                    requests.Add(request);
                }

                LoopbackResponse response = handler(request);

                await WriteResponseAsync(stream, response);
            }
        }

        static async Task<LoopbackRequest> ReadRequestAsync(NetworkStream stream)
        {
            byte[] headerBytes = await ReadHeaderBytesAsync(stream);
            string headerText = Encoding.UTF8.GetString(headerBytes);
            string[] lines = headerText.Split("\r\n");
            string[] requestLine = lines[0].Split(' ');

            string method = requestLine[0];
            string target = requestLine[1];

            Dictionary<string, string> headers = new(StringComparer.OrdinalIgnoreCase);

            foreach (string line in lines[1..])
            {
                if (string.IsNullOrEmpty(line))
                {
                    continue;
                }

                int separatorIndex = line.IndexOf(':');

                if (separatorIndex < 0)
                {
                    continue;
                }

                string name = line[..separatorIndex].Trim();
                string value = line[(separatorIndex + 1)..].Trim();
                headers[name] = value;
            }

            int contentLength = 0;

            if (headers.TryGetValue("Content-Length", out string? contentLengthValue))
            {
                contentLength = int.Parse(contentLengthValue, CultureInfo.InvariantCulture);
            }

            string body = string.Empty;

            if (contentLength > 0)
            {
                byte[] bodyBytes = new byte[contentLength];
                await ReadExactAsync(stream, bodyBytes);
                body = Encoding.UTF8.GetString(bodyBytes);
            }

            return new LoopbackRequest(method, target, headers, body);
        }

        static async Task<byte[]> ReadHeaderBytesAsync(NetworkStream stream)
        {
            List<byte> received = [];
            byte[] buffer = new byte[1];

            while (!EndsWithHeaderTerminator(received))
            {
                int read = await stream.ReadAsync(buffer);

                if (read == 0)
                {
                    break;
                }

                received.Add(buffer[0]);
            }

            if (received.Count < 4)
            {
                return received.ToArray();
            }

            return received.GetRange(0, received.Count - 4).ToArray();
        }

        static bool EndsWithHeaderTerminator(List<byte> data)
        {
            if (data.Count < 4)
            {
                return false;
            }

            int start = data.Count - 4;

            bool isCarriageReturn = data[start] == 13 && data[start + 2] == 13;
            bool isLineFeed = data[start + 1] == 10 && data[start + 3] == 10;

            return isCarriageReturn && isLineFeed;
        }

        static async Task ReadExactAsync(NetworkStream stream, byte[] destination)
        {
            int offset = 0;

            while (offset < destination.Length)
            {
                int read = await stream.ReadAsync(destination.AsMemory(offset, destination.Length - offset));

                if (read == 0)
                {
                    return;
                }

                offset += read;
            }
        }

        static async Task WriteResponseAsync(NetworkStream stream, LoopbackResponse response)
        {
            byte[] body = Encoding.UTF8.GetBytes(response.Body);

            StringBuilder builder = new();
            builder.Append("HTTP/1.1 ").Append(response.StatusCode.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(GetReasonPhrase(response.StatusCode)).Append("\r\n");
            builder.Append("Content-Type: ").Append(response.ContentType).Append("\r\n");
            builder.Append("Content-Length: ").Append(body.Length.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            builder.Append("Connection: close\r\n");
            builder.Append("\r\n");

            byte[] head = Encoding.ASCII.GetBytes(builder.ToString());

            await stream.WriteAsync(head);
            await stream.WriteAsync(body);
            await stream.FlushAsync();
        }

        static string GetReasonPhrase(int statusCode)
        {
            if (statusCode == 200)
            {
                return "OK";
            }

            if (statusCode == 201)
            {
                return "Created";
            }

            if (statusCode == 202)
            {
                return "Accepted";
            }

            if (statusCode == 400)
            {
                return "Bad Request";
            }

            if (statusCode == 401)
            {
                return "Unauthorized";
            }

            if (statusCode == 404)
            {
                return "Not Found";
            }

            if (statusCode == 409)
            {
                return "Conflict";
            }

            if (statusCode == 500)
            {
                return "Internal Server Error";
            }

            return "Status";
        }
    }
}
