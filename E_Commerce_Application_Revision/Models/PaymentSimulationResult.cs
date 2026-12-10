namespace E_Commerce_Application_Revision.Models;

public class PaymentSimulationResult
{
    public PaymentStatus Status { get; init; }

    public string TransactionId { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;
}
