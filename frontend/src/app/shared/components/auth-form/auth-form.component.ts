import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';

export interface AuthFormValue {
  name: string;
  email: string;
  phone: string;
  password: string;
}

@Component({
  selector: 'app-auth-form',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <form [formGroup]="form" (ngSubmit)="submit()" class="w-full rounded-lg border border-slate-200 bg-white p-6 shadow-[0_18px_48px_rgba(15,23,42,.10)] sm:p-8">
      <p class="text-xs font-black uppercase text-teal-700">{{ mode === 'login' ? 'Welcome back' : 'Create customer account' }}</p>
      <h1 class="mt-2 text-3xl font-black leading-tight text-slate-950">{{ mode === 'login' ? 'Sign in to manage trips' : 'Join Atithi Suite' }}</h1>
      <p class="mt-2 text-sm leading-6 text-slate-600">
        {{ mode === 'login' ? 'Access saved bookings, invoices, and cancellation options.' : 'Save traveller details and book faster next time.' }}
      </p>

      @if (mode === 'register') {
        <label class="mt-6 block">
          <span class="mb-1 block text-sm font-semibold text-slate-700">Full name</span>
          <input formControlName="name" type="text" autocomplete="name" class="h-12 w-full rounded-md border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
          @if (form.controls.name.invalid && form.controls.name.touched) {
            <p class="mt-1 text-xs font-medium text-rose-600">Name is required.</p>
          }
        </label>
        <label class="mt-4 block">
          <span class="mb-1 block text-sm font-semibold text-slate-700">Phone</span>
          <input formControlName="phone" type="tel" autocomplete="tel" class="h-12 w-full rounded-md border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
          @if (form.controls.phone.invalid && form.controls.phone.touched) {
            <p class="mt-1 text-xs font-medium text-rose-600">Phone is required.</p>
          }
        </label>
      }

      <label class="mt-4 block">
        <span class="mb-1 block text-sm font-semibold text-slate-700">Email</span>
        <input formControlName="email" type="email" autocomplete="email" class="h-12 w-full rounded-md border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
        @if (form.controls.email.invalid && form.controls.email.touched) {
          <p class="mt-1 text-xs font-medium text-rose-600">Enter a valid email address.</p>
        }
      </label>

      <label class="mt-4 block">
        <span class="mb-1 block text-sm font-semibold text-slate-700">Password</span>
        <input formControlName="password" type="password" autocomplete="new-password" class="h-12 w-full rounded-md border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
        @if (form.controls.password.invalid && form.controls.password.touched) {
          <p class="mt-1 text-xs font-medium text-rose-600">Password must be at least 8 characters.</p>
        }
      </label>

      <button
        type="submit"
        [disabled]="loading"
        class="mt-6 h-12 w-full rounded-md bg-teal-600 px-5 text-sm font-black text-white shadow-[0_12px_28px_rgba(13,148,136,.22)] transition hover:bg-teal-700 disabled:cursor-not-allowed disabled:bg-slate-400 disabled:shadow-none"
      >
        @if (loading) {
          {{ mode === 'login' ? 'Signing in...' : 'Creating account...' }}
        } @else {
          {{ mode === 'login' ? 'Sign in' : 'Create account' }}
        }
      </button>

      <p class="mt-5 text-center text-sm text-slate-600">
        @if (mode === 'login') {
          New to Atithi Suite?
          <a routerLink="/auth/register" class="font-bold text-teal-700 hover:text-teal-900">Register</a>
        } @else {
          Already registered?
          <a routerLink="/auth/login" class="font-bold text-teal-700 hover:text-teal-900">Sign in</a>
        }
      </p>
    </form>
  `,
})
export class AuthFormComponent implements OnChanges {
  private readonly fb = inject(FormBuilder);

  @Input() mode: 'login' | 'register' = 'login';
  @Input() loading = false;
  @Output() formSubmit = new EventEmitter<AuthFormValue>();

  readonly form = this.fb.nonNullable.group({
    name: [''],
    email: ['', [Validators.required, Validators.email]],
    phone: [''],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  ngOnChanges(changes: SimpleChanges) {
    if (changes['mode']) {
      const requiredWhenRegister = this.mode === 'register' ? [Validators.required] : [];
      this.form.controls.name.setValidators(requiredWhenRegister);
      this.form.controls.phone.setValidators(requiredWhenRegister);
      this.form.controls.name.updateValueAndValidity();
      this.form.controls.phone.updateValueAndValidity();
    }
  }

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.formSubmit.emit(this.form.getRawValue());
  }
}
