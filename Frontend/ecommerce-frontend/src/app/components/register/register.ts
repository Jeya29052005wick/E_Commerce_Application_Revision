import { Component, inject } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../services/auth';
import { RegisterRequest } from '../../models/auth';
import { getAuthErrorMessage } from '../../utils/api-error';

function nonBlank(control: AbstractControl): ValidationErrors | null {
  return typeof control.value === 'string' && control.value.trim().length === 0
    ? { blank: true }
    : null;
}

function passwordsMatch(control: AbstractControl): ValidationErrors | null {
  const password = control.get('password')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;
  return (
    typeof confirmPassword === 'string' &&
    confirmPassword.length > 0 &&
    password !== confirmPassword
  )
    ? { passwordMismatch: true }
    : null;
}

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: './register.css',
})
export class Register {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly registerForm = this.formBuilder.nonNullable.group(
    {
      fullName: ['', [Validators.required, nonBlank, Validators.maxLength(120)]],
      email: ['', [Validators.required, nonBlank, Validators.email]],
      phoneNumber: ['', Validators.maxLength(30)],
      password: [
        '',
        [
          Validators.required,
          Validators.minLength(8),
          Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/),
        ],
      ],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  isPasswordVisible = false;
  isConfirmPasswordVisible = false;
  isLoading = false;
  errorMessage = '';
  successMessage = '';

  togglePasswordVisibility(): void {
    this.isPasswordVisible = !this.isPasswordVisible;
  }

  toggleConfirmPasswordVisibility(): void {
    this.isConfirmPasswordVisible = !this.isConfirmPasswordVisible;
  }

  submit(): void {
    if (this.isLoading) {
      return;
    }

    this.registerForm.markAllAsTouched();
    if (this.registerForm.invalid) {
      return;
    }

    this.isLoading = true;
    this.errorMessage = '';
    const values = this.registerForm.getRawValue();
    const phoneNumber = values.phoneNumber.trim();
    const request: RegisterRequest = {
      fullName: values.fullName.trim(),
      email: values.email.trim(),
      password: values.password,
      confirmPassword: values.confirmPassword,
      ...(phoneNumber ? { phoneNumber } : {}),
    };

    this.authService
      .register(request)
      .pipe(finalize(() => (this.isLoading = false)))
      .subscribe({
        next: () => {
          this.successMessage = 'Your account was created successfully. Redirecting to sign in...';
          void this.router.navigate(['/login'], {
            queryParams: { registered: 'true' },
          });
        },
        error: (error: unknown) => {
          this.errorMessage = getAuthErrorMessage(error, 'register');
        },
      });
  }
}
