export interface CheckoutRequest {
  shippingAddress: string;
  paymentMethod: 'CashOnDelivery' | 'UpiSimulation' | 'CardSimulation';
}

