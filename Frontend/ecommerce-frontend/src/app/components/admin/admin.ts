import { AsyncPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { API_BASE_URL } from '../../config/api.config';
import { AuthService } from '../../services/auth';
import { getApiErrorMessage } from '../../utils/api-error';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [AsyncPipe, RouterLink],
  templateUrl: './admin.html',
  styleUrl: './admin.css',
})
export class Admin implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly http = inject(HttpClient);

  readonly currentUser$ = this.authService.currentUser$;
  isLoading = true;
  errorMessage = '';

  ngOnInit(): void {
    forkJoin([
      this.authService.getCurrentUser(),
      this.http.get(`${API_BASE_URL}/admin/ping`, { responseType: 'text' }),
    ])
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.isLoading = false;
        },
        error: (error: unknown) => {
          this.isLoading = false;
          this.errorMessage = getApiErrorMessage(error, 'admin dashboard');
        },
      });
  }
}
