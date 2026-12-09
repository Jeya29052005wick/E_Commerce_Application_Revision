import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { API_BASE_URL } from './config/api.config';
import { App } from './app';
import { routes } from './app.routes';

describe('App', () => {
  beforeEach(async () => {
    sessionStorage.clear();
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter(routes)],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    expect(app).toBeTruthy();
  });

  it('should render the application title and navigation', async () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.brand')?.textContent).toContain('E-Commerce Application');
    expect(compiled.querySelectorAll('nav a')).toHaveLength(6);
    expect(compiled.querySelector('nav a[href="/cart"]')).toBeTruthy();
    expect(compiled.querySelector('nav a[href="/login"]')).toBeTruthy();
    expect(compiled.querySelector('nav a[href="/register"]')).toBeTruthy();
  });

  it('should navigate to both pages and redirect unknown paths home', async () => {
    const fixture = TestBed.createComponent(App);
    const router = TestBed.inject(Router);
    const httpMock = TestBed.inject(HttpTestingController);

    fixture.detectChanges();
    await router.navigateByUrl('/products');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.products-page')).toBeTruthy();
    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([]);
    httpMock.expectOne(`${API_BASE_URL}/products`).flush([]);

    await router.navigateByUrl('/categories');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.categories-page')).toBeTruthy();
    httpMock.expectOne(`${API_BASE_URL}/categories`).flush([]);

    await router.navigateByUrl('/not-a-page');
    fixture.detectChanges();
    expect(router.url).toBe('/');
    expect(fixture.nativeElement.querySelector('.welcome')).toBeTruthy();
    httpMock.verify();
  });
});
