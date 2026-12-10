namespace E_Commerce_Application_Revision.DTOs.Order;

public class CheckoutRequest
{
    public string ShippingAddress { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = string.Empty;
}
