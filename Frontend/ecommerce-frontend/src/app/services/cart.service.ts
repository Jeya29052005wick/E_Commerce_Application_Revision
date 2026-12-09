import { HttpClient } from '@angular/common/http';
import { DestroyRef, Injectable, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  BehaviorSubject,
  EMPTY,
  Observable,
  catchError,
  distinctUntilChanged,
  map,
  switchMap,
  tap,
} from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { Cart, AddCartItemRequest, UpdateCartItemRequest } from '../models/cart.model';
import { AuthService } from './auth';
import { getCartApiErrorMessage } from '../utils/api-error';

@Injectable({
  providedIn: 'root',
})
export class CartService {
  private readonly http = inject(HttpClient);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cartUrl = `${API_BASE_URL}/cart`;
  private readonly cartCountSubject = new BehaviorSubject<number>(0);
  private readonly cartCountErrorSubject = new BehaviorSubject<string>('');

  readonly cartCount$ = this.cartCountSubject.asObservable();
  readonly cartCountError$ = this.cartCountErrorSubject.asObservable();

  constructor() {
    this.authService.currentUser$
      .pipe(
        map((user) => user?.userId ?? null),
        distinctUntilChanged(),
        switchMap((userId) => {
          if (userId === null) {
            this.cartCountSubject.next(0);
            this.cartCountErrorSubject.next('');
            return EMPTY;
          }

          return this.getCart().pipe(
            catchError((error: unknown) => {
              this.cartCountErrorSubject.next(getCartApiErrorMessage(error));
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  getCart(): Observable<Cart> {
    return this.http.get<Cart>(this.cartUrl).pipe(tap((cart) => this.updateCount(cart)));
  }

  addToCart(productId: number, quantity: number): Observable<Cart> {
    const request: AddCartItemRequest = { productId, quantity };
    return this.mutateAndRefresh(this.http.post<unknown>(`${this.cartUrl}/items`, request));
  }

  updateCartItem(cartItemId: number, quantity: number): Observable<Cart> {
    const request: UpdateCartItemRequest = { quantity };
    return this.mutateAndRefresh(
      this.http.put<unknown>(`${this.cartUrl}/items/${cartItemId}`, request),
    );
  }

  removeCartItem(cartItemId: number): Observable<Cart> {
    return this.mutateAndRefresh(
      this.http.delete<unknown>(`${this.cartUrl}/items/${cartItemId}`),
    );
  }

  clearCart(): Observable<Cart> {
    return this.mutateAndRefresh(this.http.delete<unknown>(this.cartUrl));
  }

  private mutateAndRefresh(request: Observable<unknown>): Observable<Cart> {
    return request.pipe(switchMap(() => this.getCart()));
  }

  private updateCount(cart: Cart): void {
    this.cartCountSubject.next(
      cart.items.reduce((total, item) => total + item.quantity, 0),
    );
    this.cartCountErrorSubject.next('');
  }
}
