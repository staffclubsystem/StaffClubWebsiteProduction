using Nop.Core.Domain.Payments;

namespace Nop.Plugin.Apollo.ClubSystem.Models;

/// <summary>
/// Model for the storefront Make Payment page (legacy DeferredPayment.aspx parity).
/// </summary>
public class MakePaymentModel
{
    public int OrderId { get; set; }
    public string CustomOrderNumber { get; set; } = string.Empty;
    public string OrderTotal { get; set; } = string.Empty;
    public string OrderStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; }

    /// <summary>Eligible payment methods shown in the method selector step.</summary>
    public IList<PaymentMethodModel> PaymentMethods { get; set; } = new List<PaymentMethodModel>();

    /// <summary>System name chosen by the member (bound on POST).</summary>
    public string SelectedPaymentMethodSystemName { get; set; } = string.Empty;

    /// <summary>True once a method has been selected and payment info step is shown.</summary>
    public bool PaymentInfoStep { get; set; }

    /// <summary>View component type used to render payment info (set after method selection).</summary>
    public Type? PaymentViewComponent { get; set; }

    /// <summary>Validation / process errors shown on the page.</summary>
    public IList<string> Errors { get; set; } = new List<string>();

    public class PaymentMethodModel
    {
        public string SystemName { get; set; } = string.Empty;
        public string FriendlyName { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
