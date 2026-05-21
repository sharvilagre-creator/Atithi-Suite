import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs/operators';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-admin-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <section class="legacy-login-box">
      <header class="legacy-login-title">
        <span>Sign In</span>
        <span class="legacy-login-arrow" aria-hidden="true"></span>
      </header>
      <form [formGroup]="form" (ngSubmit)="submit()" class="legacy-login-form">
        @if (error()) {
          <section class="legacy-login-error" aria-live="assertive">{{ error() }}</section>
        }

        <section class="legacy-field-row">
          <label class="legacy-text-field legacy-user-field">
            <input formControlName="email" type="text" autocomplete="username" placeholder="Username / Email*" />
          </label>
        </section>

        <section class="legacy-field-row">
          <label class="legacy-text-field legacy-password-field">
            <input formControlName="password" type="password" placeholder="Password*" />
          </label>
        </section>

        <section class="legacy-field-row legacy-submit-row">
          <button type="submit" [disabled]="loading()" class="legacy-login-button">SIGN IN</button>
        </section>

        <section class="legacy-field-row legacy-forgot-row">
          <a routerLink="/auth/admin-login">Forgot Password</a>
          <span aria-hidden="true">|</span>
          <a routerLink="/auth/register">Create New Account</a>
        </section>
      </form>
      <section class="clear"></section>
    </section>
  `,
})
export class AdminLoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly error = signal<string | null>(null);
  readonly loading = signal(false);

  readonly form = this.fb.nonNullable.group({
    email: ['', Validators.required],
    password: ['', Validators.required],
  });

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Enter your username or email and password.');
      return;
    }

    const credentials = this.form.getRawValue();
    const email = credentials.email.trim();
    if (!email || !credentials.password) {
      this.error.set('Enter your username or email and password.');
      return;
    }

    this.loading.set(true);
    this.error.set(null);

    this.auth.login({ ...credentials, email })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => {
          const returnUrl =
            this.route.snapshot.queryParamMap.get('returnUrl') ??
            this.auth.defaultAuthenticatedUrl();
          this.router.navigateByUrl(returnUrl);
        },
        error: err => this.error.set(this.getLoginErrorMessage(err)),
      });
  }

  private getLoginErrorMessage(err: unknown) {
    if (err instanceof HttpErrorResponse) {
      const apiError =
        typeof err.error?.message === 'string'
          ? err.error.message
          : typeof err.error?.error === 'string'
            ? err.error.error
            : null;

      return apiError ?? 'Invalid email or password.';
    }

    return 'Invalid email or password.';
  }
}
