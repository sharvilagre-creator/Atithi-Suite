import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <form [formGroup]="form" (ngSubmit)="submit()" class="space-y-4">
      <h2 class="text-xl font-semibold text-gray-800">Create Account</h2>

      @if (error()) {
        <div class="bg-red-50 border border-red-200 text-red-700 px-4 py-3 rounded">
          {{ error() }}
        </div>
      }

      <div>
        <label class="block text-sm font-medium text-gray-700 mb-1">Full Name</label>
        <input formControlName="name" type="text"
          class="w-full border border-gray-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-primary"
          placeholder="Rahul Sharma" />
        @if (form.controls.name.invalid && form.controls.name.touched) {
          <p class="text-red-500 text-xs mt-1">Name is required</p>
        }
      </div>

      <div>
        <label class="block text-sm font-medium text-gray-700 mb-1">Email</label>
        <input formControlName="email" type="email"
          class="w-full border border-gray-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-primary"
          placeholder="rahul@example.com" />
        @if (form.controls.email.invalid && form.controls.email.touched) {
          <p class="text-red-500 text-xs mt-1">Valid email is required</p>
        }
      </div>

      <div>
        <label class="block text-sm font-medium text-gray-700 mb-1">Password</label>
        <input formControlName="password" type="password"
          class="w-full border border-gray-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-primary"
          placeholder="Min 8 characters" />
        @if (form.controls.password.invalid && form.controls.password.touched) {
          <p class="text-red-500 text-xs mt-1">Password must be at least 8 characters</p>
        }
      </div>

      <div>
        <label class="block text-sm font-medium text-gray-700 mb-1">Register as</label>
        <select formControlName="role"
          class="w-full border border-gray-300 rounded-lg px-3 py-2 focus:outline-none focus:ring-2 focus:ring-primary">
          <option value="Customer">Customer</option>
          <option value="Owner">Hotel Owner</option>
        </select>
      </div>

      <button type="submit" [disabled]="loading()"
        class="w-full bg-primary text-white py-2 rounded-lg hover:bg-primary-dark transition-colors disabled:opacity-60">
        @if (loading()) { Creating account… } @else { Create Account }
      </button>

      <p class="text-center text-sm text-gray-600">
        Already have an account? <a routerLink="/auth/login" class="text-primary hover:underline">Sign in</a>
      </p>
    </form>
  `,
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly error = signal<string | null>(null);
  readonly loading = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    role: ['Customer' as 'Customer' | 'Owner'],
  });

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    this.error.set(null);
    const { name, ...value } = this.form.getRawValue();
    const [firstName, ...rest] = name.trim().split(/\s+/);
    this.auth.register({
      ...value,
      firstName,
      lastName: rest.join(' ') || undefined,
    }).subscribe({
      next: () => this.router.navigate(['/auth/login']),
      error: (err) => {
        this.error.set(err?.error?.message ?? 'Registration failed. Please try again.');
        this.loading.set(false);
      },
    });
  }
}
