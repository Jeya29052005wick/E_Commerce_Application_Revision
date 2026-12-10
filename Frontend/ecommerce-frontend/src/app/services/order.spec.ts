import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import { CheckoutRequest } from '../models/checkout.model';
import { CheckoutResponse, OrderResponse } from '../models/order.model';
import { OrderService } from './order.service';

describe('OrderService', () => {
  let service: OrderService;
  let httpMock: HttpTestingController;
  const order: OrderResponse = {
    orderId: 12,
    orderNumber: 'ORD-20261210',
    orderDate: '2026-12-10T10:00:00Z',
    totalAmount: 1500,
    orderStatus: 'Confirmed',
    paymentStatus: 'Paid',
    paymentMethod: 'UpiSimulation',
    shippingAddress: '123 Test Street',
    orderItems: [{
      orderItemId: 20,
      productId: 4,
      productName: 'Phone',
      unitPrice: 750,
      quantity: 2,
      subtotal: 1500,
    }],
  };
  const checkoutResponse: CheckoutResponse = {
    order,
    payment: {
      paymentStatus: 'Paid',
      paymentMethod: 'UpiSimulation',
      transactionId: 'SIM-UPISIMULATION-150000',
      message: 'Payment simulation completed successfully.',
    },
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(OrderService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('posts the checkout request to the checkout endpoint', () => {
    const request: CheckoutRequest = {
      shippingAddress: '123 Test Street',
      paymentMethod: 'UpiSimulation',
    };
    service.checkout(request).subscribe((result) => expect(result).toEqual(checkoutResponse));
    const httpRequest = httpMock.expectOne(`${API_BASE_URL}/orders/checkout`);
    expect(httpRequest.request.method).toBe('POST');
    expect(httpRequest.request.body).toEqual(request);
    httpRequest.flush(checkoutResponse);
  });

  it('handles checkout HTTP errors', () => {
    service.checkout({ shippingAddress: 'x', paymentMethod: 'CardSimulation' })
      .subscribe({ error: (error) => expect(error.status).toBe(400) });
    const httpRequest = httpMock.expectOne(`${API_BASE_URL}/orders/checkout`);
    httpRequest.flush({ message: 'Shipping address is required.' }, { status: 400, statusText: 'Bad Request' });
  });

  it('retrieves order history', () => {
    service.getOrders().subscribe((result) => expect(result).toEqual([order]));
    const httpRequest = httpMock.expectOne(`${API_BASE_URL}/orders`);
    expect(httpRequest.request.method).toBe('GET');
    httpRequest.flush([order]);
  });

  it('retrieves an order by ID', () => {
    service.getOrderById(12).subscribe((result) => expect(result).toEqual(order));
    const httpRequest = httpMock.expectOne(`${API_BASE_URL}/orders/12`);
    expect(httpRequest.request.method).toBe('GET');
    httpRequest.flush(order);
  });

  it('handles order detail HTTP errors', () => {
    service.getOrderById(999).subscribe({ error: (error) => expect(error.status).toBe(404) });
    const httpRequest = httpMock.expectOne(`${API_BASE_URL}/orders/999`);
    httpRequest.flush({ message: 'The order was not found.' }, { status: 404, statusText: 'Not Found' });
  });
});
