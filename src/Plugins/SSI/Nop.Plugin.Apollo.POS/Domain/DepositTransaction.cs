using Nop.Core;

namespace Nop.Plugin.Apollo.POS.Domain;

/// <summary>
/// Immutable payment-attempt ledger for deposits and subsequent balance payments.
/// </summary>
public sealed class DepositTransaction : BaseEntity
{

    public DepositTransaction()
    {
        Status = DepositTransactionStatus.Succeeded;
        PaymentKind = DepositPaymentKind.Deposit;
    }

    public int OrderId { get; set; }

    public Guid TransactionGuid { get; set; }

    public DepositPaymentKind PaymentKind { get; set; }

    public decimal Amount { get; set; }

    public DepositTransactionStatus Status { get; set; } = DepositTransactionStatus.Succeeded;

    public string PaymentMethodSystemName { get; set; } = string.Empty;

    public string ProviderTransactionId { get; set; } = string.Empty;

    public string ProviderTransactionResult { get; set; } = string.Empty;

    public DateTime CreatedOnUtc { get; set; }
}

public enum DepositPaymentKind
{
    /// <summary>
    /// Deposit
    /// </summary>
    Deposit = 0,

    /// <summary>
    /// Balance
    /// </summary>
    Balance = 1,

    /// <summary>
    /// Refund
    /// </summary>
    Refund = 2,
}

public enum DepositTransactionStatus
{
    /// <summary>
    /// Succeeded
    /// </summary>
    Succeeded = 0,

    /// <summary>
    /// Refunded
    /// </summary>
    Refunded = 1,

    /// <summary>
    /// Failed
    /// </summary>
    Failed = 2,

}
