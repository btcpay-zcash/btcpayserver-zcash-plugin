using System.Collections.Generic;

namespace Zkool.GraphQL;

public sealed class AccountFilter
{
    public int? Id { get; set; }
    public string Name { get; set; }
}

public sealed class NewAccountInput
{
    public string Name { get; set; }
    public string Key { get; set; }
    public string Passphrase { get; set; }
    public int Aindex { get; set; }
    public int? Birth { get; set; }
    public int? Pools { get; set; }
    public bool UseInternal { get; set; }
    public int? Hw { get; set; }
}

public sealed class RecipientInput
{
    public string Address { get; set; }
    /// <summary>Amount in ZEC, encoded as an invariant decimal string for GraphQL BigDecimal.</summary>
    public string Amount { get; set; }
    public string Memo { get; set; }
    public string AssetDesc { get; set; }
}

public sealed class PaymentInput
{
    public IReadOnlyList<RecipientInput> Recipients { get; set; }
    public int? SrcPools { get; set; }
    public bool? RecipientPaysFee { get; set; }
    public int? Confirmations { get; set; }
}
