using Moq;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Apollo.POS.Infrastructure.Gateways;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Xunit;

namespace Nop.Plugin.Apollo.POS.Tests;

public sealed class NopPosPaymentOrderGatewayTests
{
    [Fact]
    public async Task ApplyPaymentResultAsync_persists_masked_reference_and_never_persists_sensitive_card_data()
    {
        var orderGuid = Guid.NewGuid();
        var order = new Order
        {
            Id = 42,
            PaymentStatus = PaymentStatus.Pending,
            CardType = "Visa",
            CardName = "Test Member",
            CardNumber = "encrypted-card",
            CardCvv2 = "encrypted-cvv",
            CardExpirationMonth = "12",
            CardExpirationYear = "2030"
        };
        var orderService = new Mock<IOrderService>(MockBehavior.Strict);
        var paymentService = new Mock<IPaymentService>(MockBehavior.Strict);
        var encryptionService = new Mock<IEncryptionService>(MockBehavior.Strict);

        orderService.Setup(service => service.GetOrderByGuidAsync(orderGuid)).ReturnsAsync(order);
        paymentService.Setup(service => service.GetMaskedCreditCardNumber("4111111111111111")).Returns("************1111");
        encryptionService.Setup(service => service.EncryptText("************1111", "")).Returns("encrypted-mask");
        orderService.Setup(service => service.UpdateOrderAsync(order)).Returns(Task.CompletedTask);

        var gateway = new NopPosPaymentOrderGateway(encryptionService.Object, orderService.Object, paymentService.Object);
        var result = await gateway.ApplyPaymentResultAsync(
            new ProcessPaymentRequest { OrderGuid = orderGuid, CreditCardNumber = "4111111111111111" },
            new ProcessPaymentResult
            {
                NewPaymentStatus = PaymentStatus.Paid,
                AuthorizationTransactionId = "auth-id",
                AuthorizationTransactionCode = "auth-code",
                CaptureTransactionId = "capture-id"
            });

        Assert.Same(order, result);
        Assert.False(order.AllowStoringCreditCardNumber);
        Assert.Equal(string.Empty, order.CardType);
        Assert.Equal(string.Empty, order.CardName);
        Assert.Equal(string.Empty, order.CardNumber);
        Assert.Equal(string.Empty, order.CardCvv2);
        Assert.Equal(string.Empty, order.CardExpirationMonth);
        Assert.Equal(string.Empty, order.CardExpirationYear);
        Assert.Equal("encrypted-mask", order.MaskedCreditCardNumber);
        Assert.Equal("auth-id", order.AuthorizationTransactionId);
        Assert.Equal("auth-code", order.AuthorizationTransactionCode);
        Assert.Equal("capture-id", order.CaptureTransactionId);
        Assert.Equal(PaymentStatus.Pending, order.PaymentStatus);
        orderService.Verify(service => service.UpdateOrderAsync(order), Times.Once);
    }

    [Fact]
    public async Task ApplyPaymentResultAsync_persists_non_paid_provider_status()
    {
        var orderGuid = Guid.NewGuid();
        var order = new Order { Id = 43, PaymentStatus = PaymentStatus.Pending };
        var orderService = new Mock<IOrderService>(MockBehavior.Strict);
        var paymentService = new Mock<IPaymentService>(MockBehavior.Strict);
        var encryptionService = new Mock<IEncryptionService>(MockBehavior.Strict);

        orderService.Setup(service => service.GetOrderByGuidAsync(orderGuid)).ReturnsAsync(order);
        orderService.Setup(service => service.UpdateOrderAsync(order)).Returns(Task.CompletedTask);

        var gateway = new NopPosPaymentOrderGateway(encryptionService.Object, orderService.Object, paymentService.Object);
        await gateway.ApplyPaymentResultAsync(
            new ProcessPaymentRequest { OrderGuid = orderGuid },
            new ProcessPaymentResult { NewPaymentStatus = PaymentStatus.Authorized });

        Assert.Equal(PaymentStatus.Authorized, order.PaymentStatus);
        orderService.Verify(service => service.UpdateOrderAsync(order), Times.Once);
    }

    [Fact]
    public async Task ApplyPaymentResultAsync_rejects_a_request_without_a_pending_order()
    {
        var orderGuid = Guid.NewGuid();
        var orderService = new Mock<IOrderService>(MockBehavior.Strict);
        var paymentService = new Mock<IPaymentService>(MockBehavior.Strict);
        var encryptionService = new Mock<IEncryptionService>(MockBehavior.Strict);
        orderService.Setup(service => service.GetOrderByGuidAsync(orderGuid)).ReturnsAsync((Order)null!);

        var gateway = new NopPosPaymentOrderGateway(encryptionService.Object, orderService.Object, paymentService.Object);

        await Assert.ThrowsAsync<NopException>(() => gateway.ApplyPaymentResultAsync(
            new ProcessPaymentRequest { OrderGuid = orderGuid },
            new ProcessPaymentResult { NewPaymentStatus = PaymentStatus.Pending }));

        orderService.Verify(service => service.UpdateOrderAsync(It.IsAny<Order>()), Times.Never);
    }
}
