namespace E_Commerce_Application_Revision.DTOs.Order;

public class CheckoutResponse
{
    public OrderResponse Order { get; set; } = new();

    public PaymentResponse Payment { get; set; } = new();
}
