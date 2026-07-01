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
  styleUrls: ['./admin-auth-form.css'],
  template: `
    <section class="legacy-login-box">
      <header class="legacy-login-title">
        <span>Admin Portal</span>
      </header>
      @if (!mfaPending()) {
        <form [formGroup]="form" (ngSubmit)="submit()" class="legacy-login-form">
          @if (error()) {
            <section id="admin-login-error" class="legacy-login-error" aria-live="assertive" role="alert">{{ error() }}</section>
          }

          <section class="legacy-field-row">
            <label class="legacy-field-label" for="admin-login-email">Username / Email <b aria-hidden="true">*</b></label>
            <span class="legacy-text-field legacy-user-field">
              <input
                id="admin-login-email"
                name="username"
                formControlName="email"
                type="text"
                autocomplete="username"
                placeholder="Username / Email"
                [attr.aria-invalid]="isControlInvalid('email') ? 'true' : null"
                [attr.aria-describedby]="emailDescriptionIds()"
              />
            </span>
            @if (isControlInvalid('email')) {
              <section id="admin-login-email-error" class="legacy-field-error">Enter your username or email.</section>
            }
          </section>

          <section class="legacy-field-row">
            <label class="legacy-field-label" for="admin-login-password">Password <b aria-hidden="true">*</b></label>
            <span class="legacy-text-field legacy-password-field">
              <input
                id="admin-login-password"
                name="current-password"
                formControlName="password"
                [type]="passwordVisible() ? 'text' : 'password'"
                autocomplete="current-password"
                placeholder="Password"
                (keyup)="updateCapsLock($event)"
                (blur)="clearCapsLock()"
                [attr.aria-invalid]="isControlInvalid('password') ? 'true' : null"
                [attr.aria-describedby]="passwordDescriptionIds()"
              />
            </span>
            <button
              type="button"
              class="legacy-password-toggle"
              [attr.aria-label]="passwordVisible() ? 'Hide password' : 'Show password'"
              [attr.aria-pressed]="passwordVisible()"
              (click)="togglePasswordVisibility()"
            >
              @if (passwordVisible()) {
                <svg class="legacy-password-icon" aria-hidden="true" viewBox="0 0 24 24" focusable="false">
                  <path d="M3 3l18 18" />
                  <path d="M10.6 10.6a2 2 0 0 0 2.8 2.8" />
                  <path d="M9.9 4.2A10.8 10.8 0 0 1 12 4c5 0 8.6 4.2 10 8a13.4 13.4 0 0 1-3 4.5" />
                  <path d="M6.6 6.7A13.7 13.7 0 0 0 2 12c1.4 3.8 5 8 10 8 1.4 0 2.7-.3 3.9-.9" />
                </svg>
              } @else {
                <svg class="legacy-password-icon" aria-hidden="true" viewBox="0 0 24 24" focusable="false">
                  <path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" />
                  <circle cx="12" cy="12" r="3" />
                </svg>
              }
            </button>
            @if (isControlInvalid('password')) {
              <section id="admin-login-password-error" class="legacy-field-error">Enter your password.</section>
            }
            @if (capsLockOn()) {
              <section id="admin-login-caps-lock-warning" class="legacy-login-warning" aria-live="polite">Caps Lock is on.</section>
            }
          </section>

          <section class="legacy-field-row legacy-submit-row">
            <button type="submit" [disabled]="loading()" [attr.aria-busy]="loading()" class="legacy-login-button">
              <span>{{ loading() ? 'SIGNING IN...' : 'SIGN IN' }}</span>
              <svg class="legacy-login-button-icon" aria-hidden="true" viewBox="0 0 24 24" focusable="false">
                <path d="M5 12h12" />
                <path d="M13 6l6 6-6 6" />
              </svg>
            </button>
          </section>

          <section class="legacy-field-row legacy-forgot-row">
            <a routerLink="/auth/admin-forgot-password">Forgot Password</a>
            <span aria-hidden="true">|</span>
            <span>Need access? Contact administrator</span>
          </section>
        </form>
      } @else {
        <form [formGroup]="mfaForm" (ngSubmit)="verifyMfa()" class="legacy-login-form">
          @if (error()) {
            <section id="admin-login-error" class="legacy-login-error" aria-live="assertive" role="alert">{{ error() }}</section>
          }
          <p id="admin-login-mfa-help" class="legacy-login-copy">
            Enter the 6-digit verification code sent to your registered contact.
          </p>
          @if (mfaDevelopmentCode()) {
            <section class="legacy-login-success" aria-live="polite">
              Development code: <strong>{{ mfaDevelopmentCode() }}</strong>
            </section>
          }

          <section class="legacy-field-row">
            <label class="legacy-field-label" for="admin-login-mfa-code">Verification Code <b aria-hidden="true">*</b></label>
            <span class="legacy-text-field legacy-mfa-field">
              <input
                id="admin-login-mfa-code"
                name="one-time-code"
                formControlName="code"
                type="text"
                inputmode="numeric"
                autocomplete="one-time-code"
                maxlength="6"
                placeholder="6-digit code"
                [attr.aria-invalid]="isMfaCodeInvalid() ? 'true' : null"
                [attr.aria-describedby]="mfaDescriptionIds()"
              />
            </span>
            @if (isMfaCodeInvalid()) {
              <section id="admin-login-mfa-code-error" class="legacy-field-error">Enter the 6-digit verification code.</section>
            }
          </section>

          <section class="legacy-field-row legacy-submit-row">
            <button type="submit" [disabled]="loading()" [attr.aria-busy]="loading()" class="legacy-login-button">
              <span>{{ loading() ? 'VERIFYING...' : 'VERIFY & SIGN IN' }}</span>
              <svg class="legacy-login-button-icon" aria-hidden="true" viewBox="0 0 24 24" focusable="false">
                <path d="M5 12h12" />
                <path d="M13 6l6 6-6 6" />
              </svg>
            </button>
          </section>

          <section class="legacy-field-row legacy-forgot-row">
            <button type="button" class="legacy-link-button" (click)="cancelMfa()">Use another account</button>
          </section>
        </form>
      }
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
  readonly passwordVisible = signal(false);
  readonly capsLockOn = signal(false);
  readonly mfaPending = signal(false);
  readonly mfaChallengeId = signal<string | null>(null);
  readonly mfaDevelopmentCode = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.pattern(/\S/)]],
    password: ['', [Validators.required, Validators.pattern(/\S/)]],
  });

  readonly mfaForm = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
  });

  constructor() {
    if (this.route.snapshot.queryParamMap.get('sessionExpired') === '1') {
      this.error.set('Your session expired. Please sign in again.');
    }
  }

  togglePasswordVisibility() {
    this.passwordVisible.update(visible => !visible);
  }

  updateCapsLock(event: KeyboardEvent | { getModifierState?: (key: string) => boolean } | null | undefined) {
    const getModifierState = event && typeof event.getModifierState === 'function'
      ? event.getModifierState.bind(event)
      : null;

    this.capsLockOn.set(Boolean(getModifierState?.('CapsLock')));
  }

  clearCapsLock() {
    this.capsLockOn.set(false);
  }

  isControlInvalid(controlName: 'email' | 'password') {
    const control = this.form.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }

  isMfaCodeInvalid() {
    const control = this.mfaForm.controls.code;
    return control.invalid && (control.touched || control.dirty);
  }

  emailDescriptionIds() {
    return this.descriptionIds([
      this.error() ? 'admin-login-error' : null,
      this.isControlInvalid('email') ? 'admin-login-email-error' : null,
    ]);
  }

  passwordDescriptionIds() {
    return this.descriptionIds([
      this.error() ? 'admin-login-error' : null,
      this.isControlInvalid('password') ? 'admin-login-password-error' : null,
      this.capsLockOn() ? 'admin-login-caps-lock-warning' : null,
    ]);
  }

  mfaDescriptionIds() {
    return this.descriptionIds([
      'admin-login-mfa-help',
      this.error() ? 'admin-login-error' : null,
      this.isMfaCodeInvalid() ? 'admin-login-mfa-code-error' : null,
    ]);
  }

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
        next: res => {
          if (res.mfaRequired) {
            this.startMfaChallenge(res.mfaChallengeId ?? null, res.developmentMfaCode ?? null);
            return;
          }

          this.router.navigateByUrl(this.resolvePostLoginUrl());
        },
        error: err => this.error.set(this.getLoginErrorMessage(err)),
      });
  }

  verifyMfa() {
    const challengeId = this.mfaChallengeId();
    if (!challengeId) {
      this.cancelMfa();
      this.error.set('Unable to verify this sign-in. Please start again.');
      return;
    }

    if (this.mfaForm.invalid) {
      this.mfaForm.markAllAsTouched();
      this.error.set('Enter the 6-digit verification code.');
      return;
    }

    this.loading.set(true);
    this.error.set(null);

    this.auth.verifyStaffMfa({
      mfaChallengeId: challengeId,
      code: this.mfaForm.controls.code.value.trim(),
    }).pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: () => this.router.navigateByUrl(this.resolvePostLoginUrl()),
        error: err => this.error.set(this.getMfaErrorMessage(err)),
      });
  }

  cancelMfa() {
    this.mfaPending.set(false);
    this.mfaChallengeId.set(null);
    this.mfaDevelopmentCode.set(null);
    this.mfaForm.reset();
    this.form.controls.password.reset();
    this.error.set(null);
  }

  private resolvePostLoginUrl() {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl')?.trim();
    if (returnUrl && /^\/(admin|owner)(\/|\?|#|$)/.test(returnUrl)) {
      return returnUrl;
    }

    return this.auth.defaultAuthenticatedUrl();
  }

  private getLoginErrorMessage(err: unknown) {
    if (err instanceof HttpErrorResponse) {
      if (err.status === 0) {
        return 'Unable to reach the sign-in service. Please try again shortly.';
      }

      if (err.status === 429) {
        return 'Too many sign-in attempts. Please wait before trying again.';
      }

      return 'Unable to sign in. Check your credentials or contact your administrator.';
    }

    return 'Unable to sign in. Check your credentials or contact your administrator.';
  }

  private startMfaChallenge(challengeId: string | null, developmentCode: string | null) {
    if (!challengeId) {
      this.error.set('Unable to verify this sign-in. Please start again.');
      return;
    }

    this.mfaChallengeId.set(challengeId);
    this.mfaDevelopmentCode.set(developmentCode);
    this.mfaForm.reset();
    this.mfaPending.set(true);
    this.error.set(null);
  }

  private getMfaErrorMessage(err: unknown) {
    if (err instanceof HttpErrorResponse) {
      if (err.status === 0) {
        return 'Unable to reach the verification service. Please try again shortly.';
      }

      if (err.status === 429) {
        return 'Too many verification attempts. Please wait before trying again.';
      }

      return 'Invalid or expired verification code.';
    }

    return 'Invalid or expired verification code.';
  }

  private descriptionIds(ids: Array<string | null>) {
    const value = ids.filter(Boolean).join(' ');
    return value || null;
  }
}
