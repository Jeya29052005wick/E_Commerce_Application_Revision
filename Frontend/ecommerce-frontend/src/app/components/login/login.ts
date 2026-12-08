import { Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../services/auth';
import { getAuthErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly loginForm = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  isPasswordVisible = false;
  isLoading = false;
  errorMessage = '';
  successMessage =
    this.activatedRoute.snapshot.queryParamMap.get('registered') === 'true'
      ? 'Registration successful. Sign in with your new account.'
      : '';

  togglePasswordVisibility(): void {
    this.isPasswordVisible = !this.isPasswordVisible;
  }

  submit(): void {
    if (this.isLoading) {
      return;
    }

    this.loginForm.markAllAsTouched();
    if (this.loginForm.invalid) {
      return;
    }

    this.isLoading = true;
    this.errorMessage = '';
    const { email, password } = this.loginForm.getRawValue();
    this.authService
      .login({ email: email.trim(), password })
      .pipe(finalize(() => (this.isLoading = false)))
      .subscribe({
        next: (response) => {
          const returnUrl = this.getSafeReturnUrl();
          const defaultUrl =
            response.user.role.toLowerCase() === 'admin' ? '/admin' : '/profile';
          void this.router.navigateByUrl(returnUrl ?? defaultUrl);
        },
        error: (error: unknown) => {
          this.errorMessage = getAuthErrorMessage(error, 'login');
        },
      });
  }

  private getSafeReturnUrl(): string | null {
    const candidate = this.activatedRoute.snapshot.queryParamMap.get('returnUrl');
    if (!candidate || !candidate.startsWith('/') || candidate.startsWith('//')) {
      return null;
    }

    try {
      const destination = new URL(candidate, window.location.origin);
      if (destination.origin !== window.location.origin) {
        return null;
      }
      return `${destination.pathname}${destination.search}${destination.hash}`;
    } catch {
      return null;
    }
  }
}
