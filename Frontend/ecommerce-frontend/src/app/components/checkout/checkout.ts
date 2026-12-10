import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { Cart } from '../../models/cart.model';
import { CheckoutRequest } from '../../models/checkout.model';
import { CheckoutResponse } from '../../models/order.model';
import { CartService } from '../../services/cart.service';
import { OrderService } from '../../services/order.service';
import { getApiErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CurrencyPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './checkout.html',
  styleUrl: './checkout.css',
})
export class Checkout implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly cartService = inject(CartService);
  private readonly orderService = inject(OrderService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  cart: Cart | null = null;
  isLoadingCart = true;
  isSubmitting = false;
  errorMessage = '';

  readonly checkoutForm = this.fb.nonNullable.group({
    shippingAddress: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(500)]],
    paymentMethod: ['CashOnDelivery' as CheckoutRequest['paymentMethod'], Validators.required],
  });

  ngOnInit(): void {
    this.cartService
      .getCart()
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => (this.isLoadingCart = false)))
      .subscribe({
        next: (cart) => (this.cart = cart),
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'cart');
        },
      });
  }

  submit(): void {
    if (this.isSubmitting) return;
    if (this.checkoutForm.invalid) {
      this.checkoutForm.markAllAsTouched();
      return;
    }
    if (!this.cart?.items.length) {
      this.errorMessage = 'Your cart is empty. Add an item before checking out.';
      return;
    }

    this.errorMessage = '';
    this.isSubmitting = true;
    const request: CheckoutRequest = this.checkoutForm.getRawValue();
    this.orderService
      .checkout(request)
      .pipe(takeUntilDestroyed(this.destroyRef), finalize(() => (this.isSubmitting = false)))
      .subscribe({
        next: (response: CheckoutResponse) => {
          if (response?.payment?.paymentStatus === 'Failed' || response?.order?.orderStatus === 'PaymentFailed') {
            this.errorMessage = response.payment.message || 'Payment simulation failed. Your cart has been preserved.';
            return;
          }
          void this.router.navigate(['/order-confirmation'], { state: { checkoutResponse: response } });
        },
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'order');
        },
      });
  }
}
