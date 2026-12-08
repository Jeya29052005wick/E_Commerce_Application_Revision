import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../../config/api.config';
import { Category } from '../../models/category';
import { Product } from '../../models/product';
import { Products } from './products';

describe('Products', () => {
  let component: Products;
  let fixture: ComponentFixture<Products>;
  let httpMock: HttpTestingController;
  const category: Category = {
    categoryId: 2,
    name: 'Computers',
    description: null,
    isActive: true,
    createdAt: '2026-01-15T10:00:00Z',
  };
  const product: Product = {
    productId: 7,
    name: 'Laptop',
    description: 'Portable computer',
    price: 55000,
    stockQuantity: 10,
    categoryId: 2,
    categoryName: 'Computers',
    isActive: true,
    createdAt: '2026-01-15T10:00:00Z',
  };

  beforeEach(async () => {
    vi.spyOn(console, 'log').mockImplementation(() => {});
    await TestBed.configureTestingModule({
      imports: [Products],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Products);
    component = fixture.componentInstance;
    fixture.detectChanges();
    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([category]);
    httpMock.expectOne(`${API_BASE_URL}/products`).flush([product]);
    await fixture.whenStable();
    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
    vi.restoreAllMocks();
  });

  it('creates the component and loads products and categories', () => {
    expect(component).toBeTruthy();
    expect(component.products).toEqual([product]);
    expect(component.categories).toEqual([category]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Laptop');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Computers');
  });

  it('shows an empty state when no products are returned', async () => {
    component.loadProducts();
    httpMock.expectOne(`${API_BASE_URL}/products`).flush([]);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No products found');
  });

  it('shows an API error when product loading fails', async () => {
    component.loadProducts();
    httpMock.expectOne(`${API_BASE_URL}/products`).flush(
      { detail: 'Product API is unavailable' },
      { status: 503, statusText: 'Service Unavailable' },
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Product API is unavailable');
    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeTruthy();
  });

  it('loads categories into the product form dropdown', () => {
    component.startCreate();
    fixture.detectChanges();

    const categoryOptions = (fixture.nativeElement as HTMLElement).querySelectorAll(
      'form select option',
    );
    expect(categoryOptions).toHaveLength(2);
    expect(categoryOptions[1].textContent).toContain('Computers');
  });

  it('validates required name, positive price, nonnegative stock, and category', () => {
    component.startCreate();
    component.productForm.setValue({
      name: '',
      description: '',
      price: 0,
      stockQuantity: -1,
      categoryId: 0,
    });
    component.saveProduct();
    fixture.detectChanges();

    expect(component.productForm.invalid).toBe(true);
    expect(component.productForm.controls.name.touched).toBe(true);
    expect(component.productForm.controls.price.invalid).toBe(true);
    expect(component.productForm.controls.stockQuantity.invalid).toBe(true);
    expect(component.productForm.controls.categoryId.invalid).toBe(true);
    httpMock.expectNone(`${API_BASE_URL}/products`, 'invalid form must not post');
  });

  it('creates a product with normalized fields and refreshes the list', async () => {
    component.startCreate();
    component.productForm.setValue({
      name: '  Monitor ',
      description: '  4K display ',
      price: 320,
      stockQuantity: 5,
      categoryId: 2,
    });
    component.saveProduct();

    const createRequest = httpMock.expectOne(`${API_BASE_URL}/products`);
    expect(createRequest.request.method).toBe('POST');
    expect(createRequest.request.body).toEqual({
      name: 'Monitor',
      description: '4K display',
      price: 320,
      stockQuantity: 5,
      categoryId: 2,
    });
    const createdProduct: Product = {
      ...product,
      productId: 8,
      name: 'Monitor',
      description: '4K display',
      price: 320,
      stockQuantity: 5,
    };
    createRequest.flush(createdProduct);

    httpMock.expectOne(`${API_BASE_URL}/products`).flush([product, createdProduct]);
    await fixture.whenStable();
    expect(component.successMessage).toBe('Product created successfully.');
    expect(component.products).toHaveLength(2);
  });

  it('updates an existing product while preserving its active status', async () => {
    component.startEdit(product);
    component.productForm.setValue({
      name: 'Laptop Pro',
      description: 'Updated model',
      price: 62000,
      stockQuantity: 8,
      categoryId: 2,
    });
    component.saveProduct();

    const updateRequest = httpMock.expectOne(`${API_BASE_URL}/products/7`);
    expect(updateRequest.request.method).toBe('PUT');
    expect(updateRequest.request.body).toEqual({
      name: 'Laptop Pro',
      description: 'Updated model',
      price: 62000,
      stockQuantity: 8,
      categoryId: 2,
      isActive: true,
    });
    updateRequest.flush({ ...product, name: 'Laptop Pro' });
    httpMock.expectOne(`${API_BASE_URL}/products`).flush([{ ...product, name: 'Laptop Pro' }]);
    await fixture.whenStable();

    expect(component.successMessage).toBe('Product updated successfully.');
  });

  it('confirms product deletion and refreshes the list', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    component.deleteProduct(product);

    const deleteRequest = httpMock.expectOne(`${API_BASE_URL}/products/7`);
    expect(deleteRequest.request.method).toBe('DELETE');
    deleteRequest.flush(null);
    httpMock.expectOne(`${API_BASE_URL}/products`).flush([]);
    await fixture.whenStable();

    expect(component.successMessage).toBe('Product deleted successfully.');
  });

  it('filters products using the selected category endpoint', async () => {
    component.categoryFilter.setValue(2);
    const request = httpMock.expectOne(`${API_BASE_URL}/products/category/2`);
    expect(request.request.method).toBe('GET');
    request.flush([product]);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.products).toEqual([product]);
  });
});
