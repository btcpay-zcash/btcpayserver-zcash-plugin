# zkool-graphql-client

A reusable C# GraphQL client for Zkool wallets. The `Zkool.GraphQL` NuGet package targets .NET Standard 2.1 and contains HTTP transport, GraphQL documents, input models, and wallet event subscriptions. It has no BTCPay, database, logging, or dependency-injection dependencies.

## Usage

Reference `src/Zkool.GraphQL/Zkool.GraphQL.csproj` from your application, or install the package produced by `dotnet pack`.

```csharp
using Zkool.GraphQL;
using Newtonsoft.Json.Linq;

using var http = new HttpClient();
using var wallet = new ZkoolGraphQlClient(new Uri("http://localhost:8000/graphql"), http);

var accounts = await wallet.GetAccountsAsync(cancellationToken: cancellationToken);
var height = await wallet.GetCurrentHeightAsync(cancellationToken);
var addresses = await wallet.CreateAddressesAsync(1, cancellationToken);

var payment = new PaymentInput
{
    Recipients = new[]
    {
        new RecipientInput { Address = "u...", Amount = "0.001", Memo = "hello" }
    },
    Confirmations = 1
};
var prepared = await wallet.PrepareSendAsync(1, payment, cancellationToken);
var decoded = await wallet.DecodePcztAsync(prepared["prepareSend"].Value<string>(), cancellationToken);
var sent = await wallet.PayAsync(1, payment, cancellationToken);
```

Operations return the GraphQL `data` object as a Newtonsoft `JObject`, preserving the server's field names and values. Amount inputs are invariant decimal strings in ZEC; responses retain the server's numeric representation. Account IDs and heights use GraphQL's 32-bit `Int`. The client does not convert amounts to atomic units, decide whether a wallet is synchronized, validate payment success, or retry mutations. GraphQL errors throw `ZkoolGraphQlClient.GraphQlApiException`; HTTP and transport errors propagate. Supply cancellation tokens to HTTP operations.

Supported operations: accounts and viewing keys; chain height; balances; confirmed and unconfirmed transactions; individual transactions; notes; account creation; address creation; synchronization; prepare-send and PCZT fee decoding; payments; and account event subscriptions. This is the operation subset extracted from the BTCPay integration, rather than a generated client for Zkool's entire API.

## Subscriptions

```csharp
// With System.Reactive, or provide your own IObserver<GraphQLResponse<JObject>>.
using var subscription = wallet.SubscribeEvents(1, error => Console.Error.WriteLine(error))
    .Subscribe(response => Console.WriteLine(response.Data));
```

The default WebSocket endpoint uses the HTTP host and port with `/subscriptions` and `ws`/`wss`. Pass `webSocketEndpoint` to the constructor for a proxy or custom route. The client uses `graphql-transport-ws` and disables native WebSocket keepalive for compatibility with Zkool's Juniper/Warp adapter. Dispose each observer subscription to stop it, and dispose the client when finished. Consumers own reconnect policy and event processing. Keep the supplied `HttpClient` alive for the client's lifetime and dispose it separately. For authenticated stock Zkool, pass `webSocketEndpoint: null, authToken: token` to the constructor with a dedicated `HttpClient`. This sends the bearer token over HTTP and in the subscription connection-init payload.

For custom selections or additional schema operations, use `SendAsync(query, variables, cancellationToken)` and `CreateSubscriptionStream(request, handler)`. `ZkoolOperations` exposes the extracted documents, including the original narrow selections used by BTCPay.

## Development and releases

Build and test the client from the plugin repository root.

```sh
dotnet test tests/Zkool.GraphQL.Tests
dotnet pack src/Zkool.GraphQL -c Release -o artifacts
```

The plugin references this project directly. Its release version is independent of the client package version. To publish the client, push a tag such as `zkool-graphql-v1.0.0`. The client workflow tests and packs that revision and publishes `Zkool.GraphQL` to NuGet.org using the version in the tag. Before the first release, configure a NuGet.org Trusted Publishing policy for this repository, the workflow file `zkool-graphql.yml`, and the GitHub environment `nuget`. Set the GitHub Actions variable `NUGET_USER` to the NuGet.org username associated with the policy.

The plugin's regtest and packaged-plugin checkout instructions are in the repository README.
