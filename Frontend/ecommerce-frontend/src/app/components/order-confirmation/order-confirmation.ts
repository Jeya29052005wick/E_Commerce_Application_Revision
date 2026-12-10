import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CheckoutResponse } from '../../models/order.model';

@Component({
  selector: 'app-order-confirmation',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './order-confirmation.html',
  styleUrl: './order-confirmation.css',
})
export class OrderConfirmation {
  readonly response: CheckoutResponse | null =
    (history.state as { checkoutResponse?: CheckoutResponse } | null)?.checkoutResponse ?? null;

  private readonly router = inject(Router);

  get order() { return this.response?.order ?? null; }

  viewDetails(): void {
    if (this.order?.orderId) void this.router.navigate(['/orders', this.order.orderId]);
  }
}
