import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import { Category, CategoryCreate, CategoryUpdate } from '../models/category';
import { CategoryService } from './category';

describe('CategoryService', () => {
  let service: CategoryService;
  let httpMock: HttpTestingController;
  const category: Category = {
    categoryId: 3,
    name: 'Audio',
    description: 'Sound products',
    isActive: true,
    createdAt: '2026-01-15T10:00:00Z',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CategoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('gets all categories using the categories endpoint', () => {
    service.getCategories().subscribe((categories) => expect(categories).toEqual([category]));

    const request = httpMock.expectOne(`${API_BASE_URL}/categories`);
    expect(request.request.method).toBe('GET');
    request.flush([category]);
  });

  it('gets a category by ID', () => {
    service.getCategoryById(3).subscribe((result) => expect(result).toEqual(category));

    const request = httpMock.expectOne(`${API_BASE_URL}/categories/3`);
    expect(request.request.method).toBe('GET');
    request.flush(category);
  });

  it('creates a category with the supplied DTO', () => {
    const payload: CategoryCreate = { name: 'Audio', description: 'Sound products' };
    service.createCategory(payload).subscribe((result) => expect(result).toEqual(category));

    const request = httpMock.expectOne(`${API_BASE_URL}/categories`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(payload);
    request.flush(category);
  });

  it('updates a category with the supplied DTO', () => {
    const payload: CategoryUpdate = {
      name: 'Audio Equipment',
      description: null,
      isActive: true,
    };
    service.updateCategory(3, payload).subscribe((result) => expect(result).toEqual(category));

    const request = httpMock.expectOne(`${API_BASE_URL}/categories/3`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(payload);
    request.flush(category);
  });

  it('deletes a category by ID', () => {
    service.deleteCategory(3).subscribe();

    const request = httpMock.expectOne(`${API_BASE_URL}/categories/3`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
