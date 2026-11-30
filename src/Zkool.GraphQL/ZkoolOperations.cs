namespace Zkool.GraphQL;

/// <summary>GraphQL documents for the wallet operations supported by this client.</summary>
public static class ZkoolOperations
{
    public const string Synchronize = "mutation($idAccounts: [Int!]!) { synchronize(idAccounts: $idAccounts) }";

    public const string Accounts = "query { accounts { id name aindex height balance } }";

    public const string AccountViewingKeys = "query { accounts { id name ufvk } }";

    public const string AccountViewingKey = "query($id: Int!) { unifiedFullViewingKey(idAccount: $id) }";

    public const string CreateAccount = "mutation($newAccount: NewAccount!) { createAccount(newAccount: $newAccount) }";

    public const string BalanceByAccount = "query($idAccount: Int!) { balanceByAccount(idAccount: $idAccount) { height total transparent sapling orchard } }";

    public const string TransactionHistory = "query($idAccount: Int!) { transactionsByAccount(idAccount: $idAccount) { txid height notes { value address diversifierIndex pool } } unconfirmedByAccount(idAccount: $idAccount) { txid notes { value address diversifierIndex pool } } }";

    public const string TransactionById = "query($idAccount: Int!, $txid: String!) { transactionById(idAccount: $idAccount, txid: $txid) { txid height notes { pool value address diversifierIndex } } }";

    public const string UnconfirmedByAccount = "query($idAccount: Int!) { unconfirmedByAccount(idAccount: $idAccount) { txid notes { pool value address diversifierIndex } } }";

    public const string TransactionLists = "query($idAccount: Int!) { transactionsByAccount(idAccount: $idAccount) { txid height } unconfirmedByAccount(idAccount: $idAccount) { txid } }";

    public const string TransactionsByHeight = "query($idAccount: Int!, $minHeight: Int) { transactionsByAccount(idAccount: $idAccount, height: $minHeight) { txid height notes { value address diversifierIndex pool } } }";

    public const string PrepareSend = "query($idAccount: Int!, $payment: Payment!) { prepareSend(idAccount: $idAccount, payment: $payment) }";

    public const string DecodePczt = "query($pczt: String!) { decodePczt(pczt: $pczt) { fee } }";

    public const string Pay = "mutation($idAccount: Int!, $payment: Payment!) { pay(idAccount: $idAccount, payment: $payment) }";

    public const string UnconfirmedTransactionIds = "query($idAccount: Int!) { unconfirmedByAccount(idAccount: $idAccount) { txid } }";

    public const string CurrentHeight = "query { currentHeight }";

    public const string AccountIds = "query { accounts { id aindex } }";

    public const string FilteredAccounts = "query($accountFilter: AccountFilter) { accounts(accountFilter: $accountFilter) { id name height balance } }";

    public const string NewAddresses = "mutation($idAccount: Int!) { newAddresses(idAccount: $idAccount) { ua transparent sapling orchard diversifierIndex } }";

    public const string Events = "subscription($idAccount: Int!) { events(idAccount: $idAccount) { type height txid } }";

    public const string AccountBalances = "query($accountFilter: AccountFilter) { accounts(accountFilter: $accountFilter) { id balance } }";

    public const string AddressReceivers = "mutation($idAccount: Int!) { newAddresses(idAccount: $idAccount) { ua transparent sapling orchard } }";

    public const string FilteredAccountIds = "query($accountFilter: AccountFilter) { accounts(accountFilter: $accountFilter) { id } }";

    public const string NotesByAccount = "query($idAccount: Int!) { notesByAccount(idAccount: $idAccount) { id height value } }";

}
