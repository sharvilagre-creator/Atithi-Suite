import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-admin-forgot-password',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  styleUrls: ['./admin-auth-form.css'],
  template: `
    <section class="legacy-login-box">
      <header class="legacy-login-title">
        <span>Reset Access</span>
        <span class="legacy-login-arrow" aria-hidden="true"></span>
      </header>

      <form [formGroup]="form" (ngSubmit)="submit()" class="legacy-login-form">
        <p class="legacy-login-copy">
          Enter your staff username or email. Active accounts will receive reset instructions.
        </p>

        @if (message()) {
          <section class="legacy-login-success" aria-live="polite">{{ message() }}</section>
        }

        @if (error()) {
          <section class="legacy-login-error" aria-live="assertive">{{ error() }}</section>
        }

        <section class="legacy-field-row">
          <label class="legacy-text-field legacy-user-field">
            <input formControlName="identifier" type="text" autocomplete="username" placeholder="Username / Email*" />
          </label>
        </section>

        <section class="legacy-field-row legacy-submit-row">
          <button type="submit" [disabled]="loading()" class="legacy-login-button">
            {{ loading() ? 'SENDING...' : 'SEND RESET LINK' }}
          </button>
        </section>

        <section class="legacy-field-row legacy-forgot-row">
          <a routerLink="/auth/admin-login">Back to Login</a>
        </section>
      </form>
    </section>
  `,
})
export class AdminForgotPasswordComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);

  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly loading = signal(false);

  readonly form = this.fb.nonNullable.group({
    identifier: ['', Validators.required],
  });

  submit() {
    this.error.set(null);
    this.message.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Enter your staff username or email.');
      return;
    }

    const identifier = this.form.getRawValue().identifier.trim();
    if (!identifier) {
      this.error.set('Enter your staff username or email.');
      return;
    }

    this.loading.set(true);

    this.auth.requestStaffPasswordReset({ identifier })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          const developmentNote = res.developmentResetToken
            ? ` Development token: ${res.developmentResetToken}`
            : '';
          this.message.set(`If the account is active, reset instructions have been queued.${developmentNote}`);
          this.form.reset();
        },
        error: err => this.error.set(this.getResetErrorMessage(err)),
      });
  }

  private getResetErrorMessage(err: unknown) {
    if (err instanceof HttpErrorResponse && err.status === 0) {
      return 'Unable to reach the backend API. Start the API on http://localhost:5011 and try again.';
    }

    return 'Unable to queue reset instructions. Please try again.';
  }
}
