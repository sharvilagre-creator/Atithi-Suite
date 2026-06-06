import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule],
  template: `
    <div class="w-full space-y-4">
      @if (message()) {
        <p class="rounded-lg border border-teal-200 bg-teal-50 px-4 py-3 text-sm font-semibold text-teal-800">{{ message() }}</p>
      }
      @if (error()) {
        <p class="rounded-lg border border-rose-200 bg-rose-50 px-4 py-3 text-sm font-semibold text-rose-700">{{ error() }}</p>
      }
      <form class="w-full rounded-lg border border-slate-200 bg-white p-6 shadow-[0_18px_48px_rgba(15,23,42,.10)] sm:p-8" (ngSubmit)="submit()">
        <p class="text-xs font-black uppercase text-teal-700">Customer login</p>
        <h1 class="mt-2 text-3xl font-black leading-tight text-slate-950">Sign in with OTP</h1>
        <p class="mt-2 text-sm leading-6 text-slate-600">Access saved bookings, invoices, receipts, and cancellation options.</p>

        @if (step() === 'request') {
          <label class="mt-6 block">
            <span class="mb-1 block text-sm font-semibold text-slate-700">Email or mobile number</span>
            <input
              name="identifier"
              type="text"
              autocomplete="email"
              [(ngModel)]="identifier"
              class="h-12 w-full rounded-md border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-teal-600 focus:ring-4 focus:ring-teal-100"
            />
          </label>
        } @else {
          <label class="mt-6 block">
            <span class="mb-1 block text-sm font-semibold text-slate-700">OTP</span>
            <input
              name="otp"
              type="text"
              inputmode="numeric"
              autocomplete="one-time-code"
              [(ngModel)]="otp"
              class="h-12 w-full rounded-md border border-slate-300 bg-white px-3 text-sm outline-none transition focus:border-teal-600 focus:ring-4 focus:ring-teal-100"
            />
          </label>
          <button type="button" class="mt-3 text-sm font-bold text-teal-700 hover:text-teal-900" (click)="step.set('request')">
            Change email or mobile
          </button>
        }

        <button
          type="submit"
          [disabled]="loading()"
          class="mt-6 h-12 w-full rounded-md bg-teal-600 px-5 text-sm font-black text-white shadow-[0_12px_28px_rgba(13,148,136,.22)] transition hover:bg-teal-700 disabled:cursor-not-allowed disabled:bg-slate-400 disabled:shadow-none"
        >
          {{ step() === 'request' ? (loading() ? 'Sending OTP...' : 'Send OTP') : (loading() ? 'Verifying...' : 'Verify OTP') }}
        </button>
      </form>
    </div>
  `,
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly message = signal('');
  readonly error = signal('');
  readonly loading = signal(false);
  readonly step = signal<'request' | 'verify'>('request');
  identifier = '';
  otp = '';
  private otpRequestId = '';

  constructor() {
    if (this.route.snapshot.queryParamMap.get('sessionExpired') === '1') {
      this.message.set('Your session expired. Please sign in again.');
    }
  }

  submit() {
    this.error.set('');

    if (this.step() === 'request') {
      this.requestOtp();
      return;
    }

    this.verifyOtp();
  }

  private requestOtp() {
    const identifier = this.identifier.trim();
    if (!identifier) {
      this.error.set('Enter your email or mobile number.');
      return;
    }

    this.loading.set(true);
    this.auth.requestCustomerOtp({
      purpose: 'Login',
      email: identifier.includes('@') ? identifier : undefined,
      mobileNumber: identifier.includes('@') ? undefined : identifier,
    })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.otpRequestId = res.otpRequestId;
          this.step.set('verify');
          this.message.set(res.developmentOtp ? `OTP sent. Development OTP: ${res.developmentOtp}` : 'OTP sent. Enter it to continue.');
        },
        error: err => this.error.set(this.getLoginErrorMessage(err)),
      });
  }

  private verifyOtp() {
    const otp = this.otp.trim();
    if (!this.otpRequestId || !otp) {
      this.error.set('Enter the OTP.');
      return;
    }

    this.loading.set(true);
    this.auth.verifyCustomerOtp({ otpRequestId: this.otpRequestId, otp })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => {
          const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
          this.router.navigateByUrl(returnUrl || this.auth.defaultAuthenticatedUrl());
        },
        error: err => this.error.set(this.getLoginErrorMessage(err)),
      });
  }

  private getLoginErrorMessage(err: unknown) {
    if (err instanceof HttpErrorResponse) {
      if (err.status === 0) {
        return 'Unable to reach the backend API. Start the API on http://localhost:5011 and try again.';
      }

      if (err.status === 429) {
        return typeof err.error?.message === 'string' ? err.error.message : 'Too many OTP attempts. Please wait and try again.';
      }

      const apiError = typeof err.error?.error === 'string'
        ? err.error.error
        : (typeof err.error?.message === 'string' ? err.error.message : null);
      return apiError ?? 'Sign in failed. Please check your OTP and try again.';
    }

    return 'Sign in failed. Please try again.';
  }
}
