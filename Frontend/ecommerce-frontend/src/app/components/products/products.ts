import { AsyncPipe, CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, OnDestroy, OnInit, inject } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { BehaviorSubject, finalize } from 'rxjs';
import { Category } from '../../models/category';
import { Product, ProductCreate, ProductUpdate } from '../../models/product';
import { CategoryService } from '../../services/category';
import { AuthService } from '../../services/auth';
import { CartService } from '../../services/cart.service';
import { ProductService } from '../../services/product';
import { getApiErrorMessage, getCartApiErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [AsyncPipe, CurrencyPipe, ReactiveFormsModule],
  templateUrl: './products.html',
  styleUrl: './products.css',
})
export class Products implements OnInit, OnDestroy {
  private readonly productService = inject(ProductService);
  private readonly categoryService = inject(CategoryService);
  private readonly cartService = inject(CartService);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly productsLoadingState = new BehaviorSubject(false);
  private readonly categoriesLoadingState = new BehaviorSubject(false);
  private readonly formVisibleState = new BehaviorSubject(false);
  private readonly errorMessageState = new BehaviorSubject('');
  private readonly successMessageState = new BehaviorSubject('');

  readonly isLoading$ = this.productsLoadingState.asObservable();
  readonly isLoadingCategories$ = this.categoriesLoadingState.asObservable();
  readonly isFormVisible$ = this.formVisibleState.asObservable();
  readonly errorMessage$ = this.errorMessageState.asObservable();
  readonly successMessage$ = this.successMessageState.asObservable();
  readonly productForm = this.formBuilder.nonNullable.group({
    name: ['', Validators.required],
    description: [''],
    price: [0, [Validators.required, Validators.min(0.01)]],
    stockQuantity: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
    categoryId: [0, [Validators.required, Validators.min(1)]],
  });
  readonly categoryFilter = new FormControl<number | null>(null);

  products: Product[] = [];
  categories: Category[] = [];
  isSaving = false;
  editingProductId: number | null = null;
  deletingProductId: number | null = null;
  addingToCartProductId: number | null = null;
  categoryErrorMessage = '';

  get isFormVisible(): boolean {
    return this.formVisibleState.value;
  }

  set isFormVisible(visible: boolean) {
    this.formVisibleState.next(visible);
  }

  get errorMessage(): string {
    return this.errorMessageState.value;
  }

  set errorMessage(message: string) {
    this.errorMessageState.next(message);
  }

  get successMessage(): string {
    return this.successMessageState.value;
  }

  set successMessage(message: string) {
    this.successMessageState.next(message);
  }

  ngOnInit(): void {
    console.log('Products component initialized');
    this.loadCategories();
    this.loadProducts();
    this.categoryFilter.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.loadProducts());
  }

  ngOnDestroy(): void {
    console.log('Products component destroyed');
  }

  loadProducts(): void {
    this.productsLoadingState.next(true);
    this.errorMessage = '';
    const categoryId = this.categoryFilter.value;
    const request = categoryId === null
      ? this.productService.getProducts()
      : this.productService.getProductsByCategory(categoryId);

    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.productsLoadingState.next(false)),
      )
      .subscribe({
        next: (products) => (this.products = products),
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'products');
        },
      });
  }

  loadCategories(): void {
    this.categoriesLoadingState.next(true);
    this.categoryErrorMessage = '';
    this.categoryService
      .getCategories()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.categoriesLoadingState.next(false)),
      )
      .subscribe({
        next: (categories) => (this.categories = categories),
        error: (error: unknown) => {
          this.categoryErrorMessage = getApiErrorMessage(error, 'categories');
        },
      });
  }

  startCreate(): void {
    this.resetForm();
    this.successMessage = '';
    this.isFormVisible = true;
  }

  startEdit(product: Product): void {
    this.editingProductId = product.productId;
    this.productForm.setValue({
      name: product.name,
      description: product.description ?? '',
      price: product.price,
      stockQuantity: product.stockQuantity,
      categoryId: product.categoryId,
    });
    this.isFormVisible = true;
    this.errorMessage = '';
    this.successMessage = '';
  }

  cancelForm(): void {
    this.resetForm();
    this.isFormVisible = false;
  }

  saveProduct(): void {
    if (this.productForm.invalid) {
      this.productForm.markAllAsTouched();
      return;
    }

    const formValue = this.productForm.getRawValue();
    const name = formValue.name.trim();
    if (!name) {
      this.productForm.controls.name.setErrors({ required: true });
      this.productForm.controls.name.markAsTouched();
      return;
    }

    const productData: ProductCreate = {
      name,
      description: formValue.description.trim() || null,
      price: formValue.price,
      stockQuantity: formValue.stockQuantity,
      categoryId: formValue.categoryId,
    };
    const editingProduct = this.products.find(
      (product) => product.productId === this.editingProductId,
    );
    const request =
      this.editingProductId === null
        ? this.productService.createProduct(productData)
        : this.productService.updateProduct(this.editingProductId, {
            ...productData,
            isActive: editingProduct?.isActive ?? true,
          } satisfies ProductUpdate);

    this.isSaving = true;
    this.errorMessage = '';
    this.successMessage = '';
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.isSaving = false)),
      )
      .subscribe({
        next: () => {
          this.successMessage =
            this.editingProductId === null
              ? 'Product created successfully.'
              : 'Product updated successfully.';
          this.cancelForm();
          this.loadProducts();
        },
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'product');
        },
      });
  }

  deleteProduct(product: Product): void {
    if (!window.confirm(`Delete "${product.name}"? This action cannot be undone.`)) {
      return;
    }

    this.deletingProductId = product.productId;
    this.errorMessage = '';
    this.successMessage = '';
    this.productService
      .deleteProduct(product.productId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.deletingProductId = null)),
      )
      .subscribe({
        next: () => {
          this.successMessage = 'Product deleted successfully.';
          this.loadProducts();
        },
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'product', 'delete');
        },
      });
  }

  addToCart(product: Product): void {
    if (!this.authService.isAuthenticated()) {
      void this.router.navigate(['/login'], {
        queryParams: { returnUrl: '/products' },
      });
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.addingToCartProductId = product.productId;
    this.cartService
      .addToCart(product.productId, 1)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.addingToCartProductId = null)),
      )
      .subscribe({
        next: () => {
          this.successMessage = `${product.name} was added to your cart.`;
        },
        error: (error: unknown) => {
          this.errorMessage = getCartApiErrorMessage(error);
        },
      });
  }

  private resetForm(): void {
    this.productForm.reset({
      name: '',
      description: '',
      price: 0,
      stockQuantity: 0,
      categoryId: 0,
    });
    this.editingProductId = null;
    this.errorMessage = '';
  }
}
