using Zkool.GraphQL;
using System.Globalization;
using System.Threading.Tasks;

using BTCPayServer.Payments;
using BTCPayServer.Plugins.ZCash.RPC;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

// using BTCPayServer.Plugins.ZCash.RPC.Models;

namespace BTCPayServer.Plugins.ZCash.Services;

public class GenerateBlocksNoAddress
{
    [JsonProperty("nblocks")]
    public int AmountOfBlocks { get; set; }
}

public class ZcashCheckoutCheatModeExtension : ICheckoutCheatModeExtension
{
    private readonly ZcashRPCProvider _rpcProvider;
    private readonly ZcashLikeSpecificBtcPayNetwork _network;
    private readonly PaymentMethodId _paymentMethodId;

    public ZcashCheckoutCheatModeExtension(
        ZcashRPCProvider rpcProvider,
        ZcashLikeSpecificBtcPayNetwork network,
        PaymentMethodId paymentMethodId)
    {
        _rpcProvider = rpcProvider;
        _network = network;
        _paymentMethodId = paymentMethodId;
    }

    public bool Handle(PaymentMethodId paymentMethodId) => _paymentMethodId == paymentMethodId && _rpcProvider.IsConfigured(_network.CryptoCode);
    

    public async Task<ICheckoutCheatModeExtension.PayInvoiceResult> PayInvoice(
        ICheckoutCheatModeExtension.PayInvoiceContext payInvoiceContext)
    {


        var cashcow = _rpcProvider.CashCowWalletGraphQlClients[_network.CryptoCode.ToUpperInvariant()];
        var accountId = 1;
        
        await cashcow.SynchronizeAsync([accountId]);

        var payResult = await cashcow.PayAsync(accountId, new PaymentInput
        {
            Recipients = [new RecipientInput
            {
                Address = payInvoiceContext.PaymentPrompt.Destination,
                Amount = payInvoiceContext.Amount.ToString(CultureInfo.InvariantCulture)
            }]
        });

        var txId = ZkoolGraphQlBackend.RequireTransactionId(payResult["pay"]);
        return new ICheckoutCheatModeExtension.PayInvoiceResult(txId);
    }

    public async Task<ICheckoutCheatModeExtension.MineBlockResult> MineBlock(
        ICheckoutCheatModeExtension.MineBlockContext mineBlockContext)
    {
        var daemon = _rpcProvider.CashcowDaemonRpcClients[_network.CryptoCode];
        var cashcow = _rpcProvider.CashCowWalletGraphQlClients[_network.CryptoCode.ToUpperInvariant()];


        var before = await cashcow.GetCurrentHeightAsync();
        var target = before["currentHeight"]!.Value<long>() + mineBlockContext.BlockCount;
        await daemon.SendRpc10CommandAsync<int[], string[]>("generate", new[] { mineBlockContext.BlockCount });
        // Zebra acknowledges mining before lightwalletd necessarily serves those blocks.
        await ZcashRPCProvider.WaitForWalletHeightAsync(cashcow, target);
        await cashcow.SynchronizeAsync([1]);

        return new ICheckoutCheatModeExtension.MineBlockResult();
    }
}
