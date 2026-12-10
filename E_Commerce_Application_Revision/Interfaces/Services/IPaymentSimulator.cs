using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Interfaces.Services;

public interface IPaymentSimulator
{
    Task<PaymentSimulationResult> ProcessAsync(PaymentMethod paymentMethod, decimal amount);
}
