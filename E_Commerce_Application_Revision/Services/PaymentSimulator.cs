using System.Globalization;
using E_Commerce_Application_Revision.Interfaces.Services;
using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Services;

public class PaymentSimulator : IPaymentSimulator
{
    public Task<PaymentSimulationResult> ProcessAsync(
        PaymentMethod paymentMethod,
        decimal amount)
    {
        if (amount <= 0)
        {
            return Task.FromResult(new PaymentSimulationResult
            {
                Status = PaymentStatus.Failed,
                Message = "Payment simulation failed because the amount is invalid."
            });
        }

        var referenceAmount = amount.ToString("0.00", CultureInfo.InvariantCulture)
            .Replace(".", string.Empty, StringComparison.Ordinal);

        return Task.FromResult(new PaymentSimulationResult
        {
            Status = PaymentStatus.Paid,
            TransactionId = $"SIM-{paymentMethod.ToString().ToUpperInvariant()}-{referenceAmount}",
            Message = "Payment simulation completed successfully."
        });
    }
}
