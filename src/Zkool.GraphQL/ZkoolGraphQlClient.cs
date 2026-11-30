using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using GraphQL;
using GraphQL.Client.Http;
using GraphQL.Client.Serializer.Newtonsoft;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Zkool.GraphQL
{
    public partial class ZkoolGraphQlClient : IDisposable
    {
        private readonly GraphQLHttpClient _client;

        public ZkoolGraphQlClient(Uri httpEndpoint, HttpClient httpClient, Uri webSocketEndpoint = null)
            : this(httpEndpoint, httpClient, webSocketEndpoint, null) { }

        public ZkoolGraphQlClient(Uri httpEndpoint, HttpClient httpClient, Uri webSocketEndpoint, string authToken)
        {
            var wsEndpoint = new UriBuilder(httpEndpoint)
            {
                Scheme = httpEndpoint.Scheme == "https" ? "wss" : "ws",
                Path = "/subscriptions"
            }.Uri;

            var options = new GraphQLHttpClientOptions
            {
                EndPoint = httpEndpoint,
                WebSocketEndPoint = webSocketEndpoint ?? wsEndpoint,
                WebSocketProtocol = "graphql-transport-ws",
                // Juniper supplies GraphQL-level heartbeats. Its Warp adapter tries
                // to deserialize native WebSocket pong frames as JSON and closes
                // the connection when .NET sends its default 30-second keepalive.
                ConfigureWebsocketOptions = options => options.KeepAliveInterval = Timeout.InfiniteTimeSpan
            };

            if (!string.IsNullOrEmpty(authToken))
            {
                httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authToken);
                options.ConfigureWebSocketConnectionInitPayload = _ => new { authToken };
            }

            var serializer = new NewtonsoftJsonSerializer(new JsonSerializerSettings
            {
                ContractResolver = new CamelCasePropertyNamesContractResolver(),
                NullValueHandling = NullValueHandling.Ignore
            });

            _client = new GraphQLHttpClient(options, serializer, httpClient);
        }

        public async Task<JObject> SendAsync(string query, object variables = null, CancellationToken cancellationToken = default)
        {
            var request = new GraphQLRequest { Query = query, Variables = variables };

            var response = await _client.SendQueryAsync<JObject>(request, cancellationToken).ConfigureAwait(false);

            if (response.Errors?.Any() is true)
                throw new GraphQlApiException(response.Errors.Select(e => e.Message));

            return response.Data ?? new JObject();
        }

        public IObservable<GraphQLResponse<JObject>> CreateSubscriptionStream(GraphQLRequest request, Action<Exception> webSocketExceptionHandler)
            => _client.CreateSubscriptionStream<JObject>(request, webSocketExceptionHandler);

        public void Dispose() => _client.Dispose();

        public class GraphQlApiException : Exception
        {
            public GraphQlApiException(IEnumerable<string> messages) : base(string.Join("; ", messages)) { }
        }
    }
}
