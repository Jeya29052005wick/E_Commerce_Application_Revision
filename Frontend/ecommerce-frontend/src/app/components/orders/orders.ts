import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { OrderResponse } from '../../models/order.model';
import { OrderService } from '../../services/order.service';
import { getApiErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './orders.html',
  styleUrl: './orders.css',
})
export class Orders implements OnInit {
  private readonly orderService = inject(OrderService);
  private readonly destroyRef = inject(DestroyRef);
  orders: OrderResponse[] = [];
  isLoading = true;
  errorMessage = '';

  ngOnInit(): void { this.loadOrders(); }

  loadOrders(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.orderService.getOrders()
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => (this.isLoading = false)))
      .subscribe({
        next: (orders) => (this.orders = Array.isArray(orders) ? orders : []),
        error: (error: unknown) => { this.errorMessage = getApiErrorMessage(error, 'orders'); },
      });
  }
}
