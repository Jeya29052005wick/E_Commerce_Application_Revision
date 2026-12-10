import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { OrderResponse } from '../../models/order.model';
import { OrderService } from '../../services/order.service';
import { getApiErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-order-details',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, RouterLink],
  templateUrl: './order-details.html',
  styleUrl: './order-details.css',
})
export class OrderDetails implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly orderService = inject(OrderService);
  private readonly destroyRef = inject(DestroyRef);
  order: OrderResponse | null = null;
  isLoading = false;
  errorMessage = '';

  ngOnInit(): void {
    const rawId = this.route.snapshot.paramMap.get('id');
    const orderId = rawId !== null ? Number(rawId) : Number.NaN;
    if (!Number.isInteger(orderId) || orderId <= 0) {
      this.errorMessage = 'The order link is invalid.';
      return;
    }
    this.isLoading = true;
    this.orderService.getOrderById(orderId)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => (this.isLoading = false)))
      .subscribe({
        next: (order) => (this.order = order),
        error: (error: unknown) => { this.errorMessage = getApiErrorMessage(error, 'order'); },
      });
  }
}
