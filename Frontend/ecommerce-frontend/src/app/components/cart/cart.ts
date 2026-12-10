import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { Cart, CartItem } from '../../models/cart.model';
import { CartService } from '../../services/cart.service';
import { getCartApiErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CurrencyPipe, RouterLink],
  templateUrl: './cart.html',
  styleUrl: './cart.css',
})
export class CartPage implements OnInit {
  private readonly cartService = inject(CartService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);

  cart: Cart | null = null;
  isLoading = false;
  isClearing = false;
  busyCartItemId: number | null = null;
  errorMessage = '';
  successMessage = '';
  checkoutMessage = '';

  ngOnInit(): void {
    this.loadCart();
  }

  loadCart(): void {
    this.isLoading = true;
    this.errorMessage = '';
    this.cartService
      .getCart()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.isLoading = false)),
      )
      .subscribe({
        next: (cart) => (this.cart = cart),
        error: (error: unknown) => {
          this.errorMessage = getCartApiErrorMessage(error);
        },
      });
  }

  increaseQuantity(item: CartItem): void {
    this.updateQuantity(item, item.quantity + 1);
  }

  decreaseQuantity(item: CartItem): void {
    if (item.quantity <= 1) {
      return;
    }
    this.updateQuantity(item, item.quantity - 1);
  }

  removeItem(item: CartItem): void {
    this.errorMessage = '';
    this.successMessage = '';
    this.checkoutMessage = '';
    this.busyCartItemId = item.cartItemId;
    this.cartService
      .removeCartItem(item.cartItemId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.busyCartItemId = null)),
      )
      .subscribe({
        next: (cart) => {
          this.cart = cart;
          this.successMessage = `${item.productName} was removed from your cart.`;
        },
        error: (error: unknown) => {
          this.errorMessage = getCartApiErrorMessage(error, 'delete');
        },
      });
  }

  clearCart(): void {
    if (!this.cart?.items.length || this.isClearing) {
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.checkoutMessage = '';
    this.isClearing = true;
    this.cartService
      .clearCart()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.isClearing = false)),
      )
      .subscribe({
        next: (cart) => {
          this.cart = cart;
          this.successMessage = 'Your cart has been cleared.';
        },
        error: (error: unknown) => {
          this.errorMessage = getCartApiErrorMessage(error, 'delete');
        },
      });
  }

  proceedToCheckout(): void {
    if (!this.cart?.items.length || this.busyCartItemId !== null || this.isClearing) {
      return;
    }
    void this.router.navigate(['/checkout']);
  }

  private updateQuantity(item: CartItem, quantity: number): void {
    if (!Number.isInteger(quantity) || quantity < 1 || this.busyCartItemId !== null) {
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.checkoutMessage = '';
    this.busyCartItemId = item.cartItemId;
    this.cartService
      .updateCartItem(item.cartItemId, quantity)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.busyCartItemId = null)),
      )
      .subscribe({
        next: (cart) => {
          this.cart = cart;
          this.successMessage = 'Cart quantity updated.';
        },
        error: (error: unknown) => {
          this.errorMessage = getCartApiErrorMessage(error);
        },
      });
  }
}
