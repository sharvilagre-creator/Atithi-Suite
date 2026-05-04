import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-login',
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
          <section class="legacy-login-error">{{ error() }}</section>
        }

        <section class="legacy-field-row">
          <label class="legacy-text-field legacy-user-field">
            <input formControlName="email" type="email" placeholder="Username*" />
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
          <a routerLink="/auth/login">Forgot Password</a>
          <span aria-hidden="true">|</span>
          <a routerLink="/auth/register">Create New Account</a>
        </section>
      </form>
      <section class="clear"></section>
    </section>
  `,
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly error = signal<string | null>(null);
  readonly loading = signal(false);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => {
        const returnUrl =
          this.route.snapshot.queryParamMap.get('returnUrl') ??
          this.auth.defaultAuthenticatedUrl();
        this.router.navigateByUrl(returnUrl);
      },
      error: (err) => {
        this.error.set(err?.error?.message ?? 'Invalid email or password.');
        this.loading.set(false);
      },
    });
  }
}
