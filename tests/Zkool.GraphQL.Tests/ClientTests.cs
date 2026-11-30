using System.Net;
using System.Text;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Zkool.GraphQL.Tests;

public class ClientTests
{
    [Fact]
    public async Task ReadsStockViewingKeyWithBearerToken()
    {
        using var handler = new RecordingHandler("""{"data":{"unifiedFullViewingKey":"test-key"}}""");
        using var http = new HttpClient(handler);
        using var client = new ZkoolGraphQlClient(new Uri("https://wallet.example/graphql"), http,
            webSocketEndpoint: null, authToken: "wallet-test-token");
        var result = await client.GetAccountViewingKeyAsync(7);
        Assert.Equal("Bearer wallet-test-token", handler.Authorization);
        Assert.Equal("test-key", result["unifiedFullViewingKey"]!.Value<string>());
        Assert.Contains("unifiedFullViewingKey(idAccount: $id)", handler.Request!["query"]!.Value<string>());
        Assert.Equal(7, handler.Request["variables"]!["id"]!.Value<int>());
    }

    [Fact]
    public async Task PaymentPreservesDecimalPrecisionAndOptionalFields()
    {
        using var handler = new RecordingHandler("{\"data\":{\"pay\":\"txid\"}}");
        using var http = new HttpClient(handler);
        using var client = new ZkoolGraphQlClient(new Uri("https://wallet.example/graphql"), http);
        var result = await client.PayAsync(7, new PaymentInput
        {
            Recipients = new[] { new RecipientInput { Address = "u123", Amount = "0.12345678", Memo = "hello" } },
            RecipientPaysFee = false,
            Confirmations = 0
        });
        Assert.Equal("txid", result["pay"]!.Value<string>());
        Assert.Equal(ZkoolOperations.Pay, handler.Request!["query"]!.Value<string>());
        var variables = handler.Request["variables"]!;
        Assert.Equal(7, variables["idAccount"]!.Value<int>());
        Assert.Equal("0.12345678", variables["payment"]!["recipients"]![0]!["amount"]!.Value<string>());
        Assert.False(variables["payment"]!["recipientPaysFee"]!.Value<bool>());
        Assert.Equal(0, variables["payment"]!["confirmations"]!.Value<int>());
        Assert.Null(variables["payment"]!["srcPools"]);
        Assert.Null(variables["payment"]!["recipients"]![0]!["assetDesc"]);
    }

    [Fact]
    public async Task AccountCreationUsesSchemaFieldNamesAndPreservesZeroAndFalse()
    {
        using var handler = new RecordingHandler("{\"data\":{\"createAccount\":12}}");
        using var http = new HttpClient(handler);
        using var client = new ZkoolGraphQlClient(new Uri("https://wallet.example/graphql"), http);
        await client.CreateAccountAsync(new NewAccountInput { Name = "wallet", Key = "ufvk", Birth = 0 });
        var account = handler.Request!["variables"]!["newAccount"]!;
        Assert.Equal("wallet", account["name"]!.Value<string>());
        Assert.Equal(0, account["aindex"]!.Value<int>());
        Assert.Equal(0, account["birth"]!.Value<int>());
        Assert.False(account["useInternal"]!.Value<bool>());
        Assert.Null(account["passphrase"]);
    }

    [Fact]
    public async Task SynchronizeSendsAnArrayOfAccountIds()
    {
        using var handler = new RecordingHandler("{\"data\":{\"synchronize\":100}}");
        using var http = new HttpClient(handler);
        using var client = new ZkoolGraphQlClient(new Uri("https://wallet.example/graphql"), http);
        await client.SynchronizeAsync(new[] { 2, 9 });
        Assert.Equal(new[] { 2, 9 }, handler.Request!["variables"]!["idAccounts"]!.Values<int>());
    }

    [Fact]
    public async Task FilterAndMinimumHeightAreGraphQlVariables()
    {
        using var handler = new RecordingHandler("{\"data\":{}}");
        using var http = new HttpClient(handler);
        using var client = new ZkoolGraphQlClient(new Uri("https://wallet.example/graphql"), http);
        await client.GetAccountsAsync(new AccountFilter { Name = "a\"b" });
        Assert.Equal("a\"b", handler.Request!["variables"]!["accountFilter"]!["name"]!.Value<string>());
        Assert.Equal(ZkoolOperations.FilteredAccounts, handler.Request["query"]!.Value<string>());
        await client.GetTransactionsAsync(3, 123);
        Assert.Equal(123, handler.Request!["variables"]!["minHeight"]!.Value<int>());
    }

    [Fact]
    public async Task GraphQlErrorsThrowEvenWhenPartialDataIsPresent()
    {
        using var handler = new RecordingHandler("{\"data\":{\"currentHeight\":100},\"errors\":[{\"message\":\"unauthorized\"},{\"message\":\"sync failed\"}]}");
        using var http = new HttpClient(handler);
        using var client = new ZkoolGraphQlClient(new Uri("https://wallet.example/graphql"), http);
        var error = await Assert.ThrowsAsync<ZkoolGraphQlClient.GraphQlApiException>(() => client.GetCurrentHeightAsync());
        Assert.Equal("unauthorized; sync failed", error.Message);
    }

    [Fact]
    public async Task CancellationReachesTheHttpTransport()
    {
        using var handler = new RecordingHandler("{}") { WaitForCancellation = true };
        using var http = new HttpClient(handler);
        using var client = new ZkoolGraphQlClient(new Uri("https://wallet.example/graphql"), http);
        using var cts = new CancellationTokenSource();
        var pending = client.GetCurrentHeightAsync(cts.Token);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    private sealed class RecordingHandler(string response) : HttpMessageHandler
    {
        public JObject? Request { get; private set; }
        public string? Authorization { get; private set; }
        public bool WaitForCancellation { get; init; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization?.ToString();
            Request = JObject.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            if (WaitForCancellation) await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response, Encoding.UTF8, "application/json") };
        }
    }
}
