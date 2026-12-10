export type OrderStatus = 'Pending' | 'Confirmed' | 'PaymentFailed';
export type PaymentStatus = 'Pending' | 'Paid' | 'Failed';
export type PaymentMethod = 'CashOnDelivery' | 'UpiSimulation' | 'CardSimulation';

export interface OrderItemResponse {
  orderItemId: number;
  productId: number;
  productName: string;
  unitPrice: number;
  quantity: number;
  subtotal: number;
}

export interface OrderResponse {
  orderId: number;
  orderNumber: string;
  orderDate: string;
  totalAmount: number;
  orderStatus: OrderStatus;
  paymentStatus: PaymentStatus;
  paymentMethod: PaymentMethod;
  shippingAddress: string;
  orderItems: OrderItemResponse[];
}

export interface PaymentResponse {
  paymentStatus: PaymentStatus;
  paymentMethod: PaymentMethod;
  transactionId: string;
  message: string;
}

export interface CheckoutResponse {
  order: OrderResponse;
  payment: PaymentResponse;
}
