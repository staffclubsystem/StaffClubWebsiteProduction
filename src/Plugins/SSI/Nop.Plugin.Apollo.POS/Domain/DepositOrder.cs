using Nop.Core;

namespace Nop.Plugin.Apollo.POS.Domain;

/// <summary>
/// Stores the full amount, collected amount and remaining balance for a deposit order.
/// </summary>
public sealed class DepositOrder : BaseEntity
{

    public DepositOrder()
    {
        OrderTotal = 0m;
        RequiredDeposit = 0m;
        AmountPaid = 0m;
        BalanceDue = 0m;
        Status = DepositOrderStatus.AwaitingDeposit;
    }   

    public int OrderId { get; set; }

    public decimal OrderTotal { get; set; }

    public decimal RequiredDeposit { get; set; }

    public decimal AmountPaid { get; set; }

    public decimal BalanceDue { get; set; }

    public DepositOrderStatus Status { get; set; }

    public DateTime CreatedOnUtc { get; set; }

    public DateTime UpdatedOnUtc { get; set; }

}

public enum DepositOrderStatus
{
    /// <summary>
    /// AwaitingDeposit
    /// </summary>
    AwaitingDeposit = 0,

    /// <summary>
    /// DepositPaid
    /// </summary>
    DepositPaid = 0,

    /// <summary>
    /// Paid
    /// </summary>
    Paid = 0,

}