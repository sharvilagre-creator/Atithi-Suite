using AtithiSuite.Application.Services;

namespace AtithiSuite.Infrastructure.Payments;

public sealed class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly RazorpayPaymentGatewayService _razorpay;

    public PaymentGatewayFactory(RazorpayPaymentGatewayService razorpay) => _razorpay = razorpay;

    public IPaymentGatewayService GetService(string providerCode)
    {
        if (providerCode.Equals("RAZORPAY", StringComparison.OrdinalIgnoreCase) ||
            providerCode.Equals("Razorpay", StringComparison.OrdinalIgnoreCase))
        {
            return _razorpay;
        }

        throw new NotSupportedException($"Payment gateway provider '{providerCode}' is not implemented for MVP.");
    }
}
