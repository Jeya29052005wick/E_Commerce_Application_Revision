import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import { Product, ProductCreate, ProductUpdate } from '../models/product';
import { ProductService } from './product';

describe('ProductService', () => {
  let service: ProductService;
  let httpMock: HttpTestingController;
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

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('gets all products using the products endpoint', () => {
    service.getProducts().subscribe((products) => expect(products).toEqual([product]));

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);
    expect(request.request.method).toBe('GET');
    request.flush([product]);
  });

  it('gets a product by ID', () => {
    service.getProductById(7).subscribe((result) => expect(result).toEqual(product));

    const request = httpMock.expectOne(`${API_BASE_URL}/products/7`);
    expect(request.request.method).toBe('GET');
    request.flush(product);
  });

  it('gets products by category ID', () => {
    service.getProductsByCategory(2).subscribe((result) => expect(result).toEqual([product]));

    const request = httpMock.expectOne(`${API_BASE_URL}/products/category/2`);
    expect(request.request.method).toBe('GET');
    request.flush([product]);
  });

  it('creates a product with the supplied DTO', () => {
    const payload: ProductCreate = {
      name: 'Laptop',
      description: 'Portable computer',
      price: 55000,
      stockQuantity: 10,
      categoryId: 2,
    };
    service.createProduct(payload).subscribe((result) => expect(result).toEqual(product));

    const request = httpMock.expectOne(`${API_BASE_URL}/products`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(payload);
    request.flush(product);
  });

  it('updates a product with the supplied DTO', () => {
    const payload: ProductUpdate = {
      name: 'Laptop Pro',
      description: null,
      price: 65000,
      stockQuantity: 8,
      categoryId: 2,
      isActive: true,
    };
    service.updateProduct(7, payload).subscribe((result) => expect(result).toEqual(product));

    const request = httpMock.expectOne(`${API_BASE_URL}/products/7`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(payload);
    request.flush(product);
  });

  it('deletes a product by ID', () => {
    service.deleteProduct(7).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/products/7`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
