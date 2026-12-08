import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { BehaviorSubject, finalize } from 'rxjs';
import { Category, CategoryCreate, CategoryUpdate } from '../../models/category';
import { CategoryService } from '../../services/category';
import { getApiErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [AsyncPipe, DatePipe, ReactiveFormsModule],
  templateUrl: './categories.html',
  styleUrl: './categories.css',
})
export class Categories implements OnInit {
  private readonly categoryService = inject(CategoryService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly loadingState = new BehaviorSubject(false);
  private readonly formVisibleState = new BehaviorSubject(false);
  private readonly errorMessageState = new BehaviorSubject('');
  private readonly successMessageState = new BehaviorSubject('');

  readonly isLoading$ = this.loadingState.asObservable();
  readonly isFormVisible$ = this.formVisibleState.asObservable();
  readonly errorMessage$ = this.errorMessageState.asObservable();
  readonly successMessage$ = this.successMessageState.asObservable();
  readonly categoryForm = this.formBuilder.nonNullable.group({
    name: ['', Validators.required],
    description: [''],
  });

  categories: Category[] = [];
  isSaving = false;
  editingCategoryId: number | null = null;
  deletingCategoryId: number | null = null;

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
    this.loadCategories();
  }

  loadCategories(): void {
    this.loadingState.next(true);
    this.errorMessage = '';
    this.categoryService
      .getCategories()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loadingState.next(false)),
      )
      .subscribe({
        next: (categories) => (this.categories = categories),
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'categories');
        },
      });
  }

  startCreate(): void {
    this.resetForm();
    this.successMessage = '';
    this.isFormVisible = true;
  }

  startEdit(category: Category): void {
    this.editingCategoryId = category.categoryId;
    this.categoryForm.setValue({
      name: category.name,
      description: category.description ?? '',
    });
    this.isFormVisible = true;
    this.errorMessage = '';
    this.successMessage = '';
  }

  cancelForm(): void {
    this.resetForm();
    this.isFormVisible = false;
  }

  saveCategory(): void {
    if (this.categoryForm.invalid) {
      this.categoryForm.markAllAsTouched();
      return;
    }

    const formValue = this.categoryForm.getRawValue();
    const name = formValue.name.trim();
    if (!name) {
      this.categoryForm.controls.name.setErrors({ required: true });
      this.categoryForm.controls.name.markAsTouched();
      return;
    }

    const categoryData: CategoryCreate = {
      name,
      description: formValue.description.trim() || null,
    };
    const editingCategory = this.categories.find(
      (category) => category.categoryId === this.editingCategoryId,
    );
    const request =
      this.editingCategoryId === null
        ? this.categoryService.createCategory(categoryData)
        : this.categoryService.updateCategory(this.editingCategoryId, {
            ...categoryData,
            isActive: editingCategory?.isActive ?? true,
          } satisfies CategoryUpdate);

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
            this.editingCategoryId === null
              ? 'Category created successfully.'
              : 'Category updated successfully.';
          this.cancelForm();
          this.loadCategories();
        },
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'category');
        },
      });
  }

  deleteCategory(category: Category): void {
    if (
      !window.confirm(
        `Delete "${category.name}"? This action cannot be undone.`,
      )
    ) {
      return;
    }

    this.deletingCategoryId = category.categoryId;
    this.errorMessage = '';
    this.successMessage = '';
    this.categoryService
      .deleteCategory(category.categoryId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => (this.deletingCategoryId = null)),
      )
      .subscribe({
        next: () => {
          this.successMessage = 'Category deleted successfully.';
          this.loadCategories();
        },
        error: (error: unknown) => {
          this.errorMessage = getApiErrorMessage(error, 'category', 'delete');
        },
      });
  }

  private resetForm(): void {
    this.categoryForm.reset({ name: '', description: '' });
    this.editingCategoryId = null;
    this.errorMessage = '';
  }
}
