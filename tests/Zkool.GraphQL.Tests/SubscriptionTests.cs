using System.Net.WebSockets;
using System.Text;
using GraphQL;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Zkool.GraphQL.Tests;

public class SubscriptionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EventsUseTransportWsAndTheConfiguredEndpoint(bool customEndpoint)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var receivedRequest = new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        app.UseWebSockets();
        var authToken = customEndpoint ? "wallet-test-token" : null;
        var path = customEndpoint ? "/custom-events" : "/subscriptions";
        app.Map(path, async context =>
        {
            Assert.Contains("graphql-transport-ws", context.WebSockets.WebSocketRequestedProtocols);
            using var socket = await context.WebSockets.AcceptWebSocketAsync("graphql-transport-ws");
            var init = await Receive(socket, timeout.Token);
            Assert.Equal("connection_init", init["type"]!.Value<string>());
            Assert.Equal(authToken, init.SelectToken("payload.authToken")?.Value<string>());
            await Send(socket, new JObject { ["type"] = "connection_ack" }, timeout.Token);
            var subscribe = await Receive(socket, timeout.Token);
            receivedRequest.TrySetResult(subscribe);
            await Send(socket, new JObject
            {
                ["id"] = subscribe["id"]!.DeepClone(),
                ["type"] = "next",
                ["payload"] = new JObject { ["data"] = new JObject { ["events"] = new JObject { ["type"] = "TX", ["height"] = 0, ["txid"] = "abc" } } }
            }, timeout.Token);
            // Disposing a subscription sends the protocol's complete message.
            var complete = await Receive(socket, timeout.Token);
            Assert.Equal("complete", complete["type"]!.Value<string>());
            completed.TrySetResult();
        });
        await app.StartAsync(timeout.Token);
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var http = new HttpClient();
        using var client = new ZkoolGraphQlClient(new Uri(address + "/graphql"), http,
            customEndpoint ? new Uri(address.Replace("http://", "ws://") + path) : null, authToken);
        var observer = new EventObserver();
        using (client.SubscribeEvents(42, observer.Fail).Subscribe(observer))
        {
            var response = await observer.Response.Task.WaitAsync(timeout.Token);
            Assert.Equal("abc", response.Data["events"]!["txid"]!.Value<string>());
            var request = await receivedRequest.Task.WaitAsync(timeout.Token);
            Assert.Equal("subscribe", request["type"]!.Value<string>());
            Assert.Equal(ZkoolOperations.Events, request["payload"]!["query"]!.Value<string>());
            Assert.Equal(42, request["payload"]!["variables"]!["idAccount"]!.Value<int>());
        }
        await completed.Task.WaitAsync(timeout.Token);
        await app.StopAsync(timeout.Token);
    }

    private static async Task<JObject> Receive(WebSocket socket, CancellationToken token)
    {
        using var message = new MemoryStream();
        var buffer = new byte[4096];
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);
        return JObject.Parse(Encoding.UTF8.GetString(message.ToArray()));
    }

    private static Task Send(WebSocket socket, JObject message, CancellationToken token)
        => socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(message.ToString())), WebSocketMessageType.Text, true, token);

    private sealed class EventObserver : IObserver<GraphQLResponse<JObject>>
    {
        public TaskCompletionSource<GraphQLResponse<JObject>> Response { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void OnNext(GraphQLResponse<JObject> value) => Response.TrySetResult(value);
        public void OnError(Exception error) => Fail(error);
        public void OnCompleted() { }
        public void Fail(Exception error) => Response.TrySetException(error);
    }
}
