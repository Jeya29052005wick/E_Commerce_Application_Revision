import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { CheckoutRequest } from '../models/checkout.model';
import { CheckoutResponse, OrderResponse } from '../models/order.model';

@Injectable({
  providedIn: 'root',
})
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly ordersUrl = `${API_BASE_URL}/orders`;

  checkout(request: CheckoutRequest): Observable<CheckoutResponse> {
    return this.http
      .post<CheckoutResponse>(`${this.ordersUrl}/checkout`, request)
      .pipe(catchError((error) => throwError(() => error)));
  }

  getOrders(): Observable<OrderResponse[]> {
    return this.http
      .get<OrderResponse[]>(this.ordersUrl)
      .pipe(catchError((error) => throwError(() => error)));
  }

  getOrderById(orderId: number): Observable<OrderResponse> {
    return this.http
      .get<OrderResponse>(`${this.ordersUrl}/${orderId}`)
      .pipe(catchError((error) => throwError(() => error)));
  }
}
