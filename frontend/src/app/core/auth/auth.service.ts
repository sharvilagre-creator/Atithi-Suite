import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import type { AuthState, LoginRequest, RegisterRequest, AuthResponse } from '../models/auth.model';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  readonly currentUser = signal<AuthState | null>(null);
  readonly isAuthenticated = computed(() => this.currentUser() !== null);
  readonly isOwner = computed(() => this.currentUser()?.role === 'Owner');
  readonly isAdmin = computed(() => this.currentUser()?.role === 'Admin');
  readonly isCustomer = computed(() => this.currentUser()?.role === 'Customer');
  readonly accessToken = computed(() => this.currentUser()?.accessToken ?? null);

  login(body: LoginRequest) {
    return this.http.post<AuthResponse>('/api/auth/login', body).pipe(
      tap(res => this.currentUser.set(this.toAuthState(res)))
    );
  }

  register(body: RegisterRequest) {
    return this.http.post<{ message: string }>('/api/auth/register', body);
  }

  refresh() {
    return this.http.post<{ accessToken: string }>('/api/auth/refresh', {}, { withCredentials: true }).pipe(
      tap(res => this.currentUser.update(u => u ? { ...u, accessToken: res.accessToken } : null))
    );
  }

  logout() {
    return this.http.post<void>('/api/auth/logout', {}).pipe(
      tap(() => {
        this.currentUser.set(null);
        this.router.navigate(['/']);
      })
    );
  }

  defaultAuthenticatedUrl() {
    const role = this.currentUser()?.role;

    if (role === 'Admin') return '/admin/overview';
    if (role === 'Owner') return '/owner/dashboard';
    if (role === 'Customer') return '/bookings/my';

    return '/';
  }

  private toAuthState(res: AuthResponse): AuthState {
    const role = this.pickPrimaryRole(res.user.roles);
    const name = [res.user.firstName, res.user.lastName].filter(Boolean).join(' ');

    return {
      userId: res.user.userId,
      email: res.user.email,
      name: name || res.user.email,
      role,
      accessToken: res.accessToken,
    };
  }

  private pickPrimaryRole(roles: AuthResponse['user']['roles']): AuthState['role'] {
    if (roles.includes('Admin')) return 'Admin';
    if (roles.includes('Owner')) return 'Owner';

    return 'Customer';
  }
}
