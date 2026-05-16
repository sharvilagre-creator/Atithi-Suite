import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { AuthFormComponent, type AuthFormValue } from '../../shared/components/auth-form/auth-form.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [AuthFormComponent],
  template: `
    @if (message()) {
      <p class="mb-4 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm font-semibold text-emerald-700">{{ message() }}</p>
    }
    <app-auth-form mode="login" (formSubmit)="submit($event)" />
  `,
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly message = signal('Demo mode: use any valid email and an 8 character password.');

  submit(value: AuthFormValue) {
    this.auth.currentUser.set({
      userId: 'customer-demo',
      email: value.email,
      name: value.email.split('@')[0] || 'Customer',
      role: 'Customer',
      accessToken: 'mock-token',
    });
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/bookings/my';
    this.router.navigateByUrl(returnUrl);
  }
}
