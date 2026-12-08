import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../../config/api.config';
import { Category } from '../../models/category';
import { Categories } from './categories';

describe('Categories', () => {
  let component: Categories;
  let fixture: ComponentFixture<Categories>;
  let httpMock: HttpTestingController;
  const category: Category = {
    categoryId: 3,
    name: 'Audio',
    description: 'Sound products',
    isActive: true,
    createdAt: '2026-01-15T10:00:00Z',
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Categories],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Categories);
    component = fixture.componentInstance;
    fixture.detectChanges();
    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([category]);
    await fixture.whenStable();
    fixture.detectChanges();
  });

  afterEach(() => httpMock.verify());

  it('creates the category component and loads categories', () => {
    expect(component).toBeTruthy();
    expect(component.categories).toEqual([category]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Audio');
  });

  it('shows an empty state when the API returns no categories', async () => {
    component.loadCategories();
    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([]);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No categories found');
  });

  it('shows a useful error when category loading fails', async () => {
    component.loadCategories();
    httpMock.expectOne(`${API_BASE_URL}/categories`).flush(
      { title: 'Service unavailable' },
      { status: 503, statusText: 'Service Unavailable' },
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Service unavailable');
    expect(fixture.nativeElement.querySelector('[role="alert"]')).toBeTruthy();
  });

  it('requires a category name before submitting', () => {
    component.startCreate();
    component.saveCategory();

    expect(component.categoryForm.controls.name.touched).toBe(true);
    expect(component.categoryForm.invalid).toBe(true);
    httpMock.expectNone(`${API_BASE_URL}/categories`, 'invalid form must not post');
  });

  it('creates a category and refreshes the list', async () => {
    component.startCreate();
    component.categoryForm.setValue({ name: '  Accessories  ', description: ' Extras ' });
    component.saveCategory();

    const createRequest = httpMock.expectOne(`${API_BASE_URL}/categories`);
    expect(createRequest.request.method).toBe('POST');
    expect(createRequest.request.body).toEqual({
      name: 'Accessories',
      description: 'Extras',
    });
    createRequest.flush({ ...category, categoryId: 4, name: 'Accessories' });

    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([
      category,
      { ...category, categoryId: 4, name: 'Accessories' },
    ]);
    await fixture.whenStable();
    expect(component.successMessage).toBe('Category created successfully.');
    expect(component.categories).toHaveLength(2);
  });

  it('updates an existing category and preserves its active status', async () => {
    component.startEdit(category);
    component.categoryForm.setValue({ name: 'Audio Gear', description: '' });
    component.saveCategory();

    const updateRequest = httpMock.expectOne(`${API_BASE_URL}/categories/3`);
    expect(updateRequest.request.method).toBe('PUT');
    expect(updateRequest.request.body).toEqual({
      name: 'Audio Gear',
      description: null,
      isActive: true,
    });
    updateRequest.flush({ ...category, name: 'Audio Gear', description: null });

    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([
      { ...category, name: 'Audio Gear', description: null },
    ]);
    await fixture.whenStable();
    expect(component.successMessage).toBe('Category updated successfully.');
  });

  it('confirms category deletion and refreshes after success', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    component.deleteCategory(category);

    const deleteRequest = httpMock.expectOne(`${API_BASE_URL}/categories/3`);
    expect(deleteRequest.request.method).toBe('DELETE');
    deleteRequest.flush(null);
    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([]);
    await fixture.whenStable();

    expect(component.successMessage).toBe('Category deleted successfully.');
  });

  it('reports when a category cannot be deleted because it is in use', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    component.deleteCategory(category);
    httpMock.expectOne(`${API_BASE_URL}/categories/3`).flush(null, {
      status: 409,
      statusText: 'Conflict',
    });
    fixture.detectChanges();

    expect(component.errorMessage).toContain('may still be in use');
  });
});
