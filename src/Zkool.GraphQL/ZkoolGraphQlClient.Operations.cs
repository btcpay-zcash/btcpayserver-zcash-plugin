using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GraphQL;
using Newtonsoft.Json.Linq;

namespace Zkool.GraphQL;

public partial class ZkoolGraphQlClient
{
    // Return the GraphQL data object without applying consumer-specific wallet mappings.
    public Task<JObject> GetCurrentHeightAsync(CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.CurrentHeight, cancellationToken: cancellationToken);

    public Task<JObject> GetAccountsAsync(AccountFilter filter = null, CancellationToken cancellationToken = default)
        => filter == null
            ? SendAsync(ZkoolOperations.Accounts, cancellationToken: cancellationToken)
            : SendAsync(ZkoolOperations.FilteredAccounts, new { accountFilter = filter }, cancellationToken);

    /// <summary>Requires a wallet schema that exposes Account.ufvk. Use GetAccountViewingKeyAsync with stock Zkool.</summary>
    public Task<JObject> GetAccountViewingKeysAsync(CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.AccountViewingKeys, cancellationToken: cancellationToken);

    public Task<JObject> GetAccountViewingKeyAsync(int accountId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.AccountViewingKey, new { id = accountId }, cancellationToken);

    public Task<JObject> GetBalanceAsync(int accountId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.BalanceByAccount, new { idAccount = accountId }, cancellationToken);

    public Task<JObject> GetTransactionHistoryAsync(int accountId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.TransactionHistory, new { idAccount = accountId }, cancellationToken);

    public Task<JObject> GetTransactionListsAsync(int accountId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.TransactionLists, new { idAccount = accountId }, cancellationToken);

    public Task<JObject> GetTransactionsAsync(int accountId, int? minHeight = null, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.TransactionsByHeight, new { idAccount = accountId, minHeight }, cancellationToken);

    public Task<JObject> GetTransactionAsync(int accountId, string transactionId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.TransactionById, new { idAccount = accountId, txid = transactionId }, cancellationToken);

    public Task<JObject> GetUnconfirmedTransactionsAsync(int accountId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.UnconfirmedByAccount, new { idAccount = accountId }, cancellationToken);

    public Task<JObject> GetNotesAsync(int accountId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.NotesByAccount, new { idAccount = accountId }, cancellationToken);

    public Task<JObject> PrepareSendAsync(int accountId, PaymentInput payment, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.PrepareSend, new { idAccount = accountId, payment }, cancellationToken);

    public Task<JObject> DecodePcztAsync(string pczt, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.DecodePczt, new { pczt }, cancellationToken);

    public Task<JObject> CreateAccountAsync(NewAccountInput account, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.CreateAccount, new { newAccount = account }, cancellationToken);

    public Task<JObject> CreateAddressesAsync(int accountId, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.NewAddresses, new { idAccount = accountId }, cancellationToken);

    public Task<JObject> SynchronizeAsync(IReadOnlyList<int> accountIds, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.Synchronize, new { idAccounts = accountIds }, cancellationToken);

    public Task<JObject> PayAsync(int accountId, PaymentInput payment, CancellationToken cancellationToken = default)
        => SendAsync(ZkoolOperations.Pay, new { idAccount = accountId, payment }, cancellationToken);

    /// <summary>Subscribe to raw wallet events. Dispose the observer's subscription to stop listening.</summary>
    public IObservable<GraphQLResponse<JObject>> SubscribeEvents(int accountId, Action<Exception> webSocketExceptionHandler = null)
        => CreateSubscriptionStream(new GraphQLRequest
        {
            Query = ZkoolOperations.Events,
            Variables = new { idAccount = accountId }
        }, webSocketExceptionHandler);
}
