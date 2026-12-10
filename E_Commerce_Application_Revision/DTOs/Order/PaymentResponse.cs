namespace E_Commerce_Application_Revision.DTOs.Order;

public class PaymentResponse
{
    public string PaymentStatus { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = string.Empty;

    public string TransactionId { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
