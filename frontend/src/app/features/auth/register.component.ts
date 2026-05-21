import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { AuthFormComponent, type AuthFormValue } from '../../shared/components/auth-form/auth-form.component';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [AuthFormComponent],
  template: `
    @if (message()) {
      <p class="mb-4 rounded-xl border border-teal-200 bg-teal-50 px-4 py-3 text-sm font-semibold text-teal-800">{{ message() }}</p>
    }
    <app-auth-form mode="register" (formSubmit)="submit($event)" />
  `,
})
export class RegisterComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly message = signal('Demo registration creates a local customer session.');

  submit(value: AuthFormValue) {
    const [firstName, ...rest] = value.name.trim().split(/\s+/);
    this.auth.currentUser.set({
      userId: 'customer-demo',
      email: value.email,
      name: [firstName, ...rest].join(' '),
      role: 'Customer',
      roles: ['Customer'],
      roleCodes: ['CUSTOMER'],
      userType: 'Customer',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'mock-token',
    });
    this.router.navigate(['/bookings/my']);
  }
}
