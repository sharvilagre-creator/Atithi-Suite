import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { finalize } from 'rxjs/operators';
import type { CustomerNotificationPreferences, CustomerProfile } from '../../core/models/customer-api.model';
import { CustomerProfileService } from '../../core/services/customer-profile.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="bg-slate-50 py-8">
      <div class="mx-auto max-w-5xl px-4 sm:px-6 lg:px-8">
        <div class="mb-6">
          <p class="text-sm font-bold uppercase tracking-wide text-teal-700">Account</p>
          <h1 class="mt-1 text-3xl font-black text-slate-950">Profile</h1>
          <p class="mt-2 text-sm text-slate-600">Manage traveller details used during checkout.</p>
        </div>

        @if (loading()) {
          <div data-testid="profile-loading" class="rounded-lg border border-slate-200 bg-white p-6 shadow-sm">
            <div class="h-4 w-40 animate-pulse rounded bg-slate-200"></div>
            <div class="mt-6 grid gap-4 sm:grid-cols-2">
              <div class="h-11 animate-pulse rounded-md bg-slate-200"></div>
              <div class="h-11 animate-pulse rounded-md bg-slate-200"></div>
              <div class="h-11 animate-pulse rounded-md bg-slate-200"></div>
              <div class="h-11 animate-pulse rounded-md bg-slate-200"></div>
            </div>
          </div>
        } @else {
          @if (error()) {
            <p data-testid="profile-error" class="mb-4 rounded-lg border border-rose-200 bg-rose-50 px-4 py-3 text-sm font-semibold text-rose-700">{{ error() }}</p>
          }
          @if (saved()) {
            <p data-testid="profile-saved" class="mb-4 rounded-lg border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm font-semibold text-emerald-700">Profile saved.</p>
          }

          @if (profile()) {
            <div class="grid gap-6 lg:grid-cols-[320px_1fr]">
              <aside class="rounded-lg border border-slate-200 bg-white p-6 shadow-sm lg:self-start">
                <div class="grid h-20 w-20 place-items-center rounded-lg bg-teal-600 text-3xl font-black text-white">
                  {{ initial(profile()?.firstName) }}{{ initial(profile()?.lastName) }}
                </div>
                <h2 class="mt-4 text-2xl font-black text-slate-950">{{ displayName() }}</h2>
                <div class="mt-5 grid gap-3 rounded-lg bg-slate-50 p-4 text-sm">
                  <div class="flex justify-between gap-3">
                    <span class="text-slate-500">Currency</span>
                    <span class="font-bold text-slate-900">{{ profile()!.preferredCurrency }}</span>
                  </div>
                  <div class="flex justify-between gap-3">
                    <span class="text-slate-500">Language</span>
                    <span class="font-bold text-slate-900">{{ profile()!.preferredLanguageCode || 'en-IN' }}</span>
                  </div>
                  <div class="flex justify-between gap-3">
                    <span class="text-slate-500">Mobile</span>
                    <span class="font-bold text-slate-900">{{ profile()!.mobileNumber || 'Not set' }}</span>
                  </div>
                </div>
              </aside>

              <form [formGroup]="form" (ngSubmit)="save()" class="rounded-lg border border-slate-200 bg-white p-6 shadow-sm">
                <h2 class="text-xl font-black text-slate-950">Traveller information</h2>
                <div class="mt-5 grid gap-4 sm:grid-cols-2">
                  <label class="block">
                    <span class="mb-1 block text-sm font-semibold text-slate-700">First name</span>
                    <input formControlName="firstName" class="h-11 w-full rounded-md border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                  </label>
                  <label class="block">
                    <span class="mb-1 block text-sm font-semibold text-slate-700">Last name</span>
                    <input formControlName="lastName" class="h-11 w-full rounded-md border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                  </label>
                  <label class="block">
                    <span class="mb-1 block text-sm font-semibold text-slate-700">Email</span>
                    <input formControlName="email" type="email" class="h-11 w-full rounded-md border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                  </label>
                  <label class="block">
                    <span class="mb-1 block text-sm font-semibold text-slate-700">Mobile number</span>
                    <input formControlName="mobileNumber" class="h-11 w-full rounded-md border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                  </label>
                  <label class="block">
                    <span class="mb-1 block text-sm font-semibold text-slate-700">Preferred currency</span>
                    <select formControlName="preferredCurrency" class="h-11 w-full rounded-md border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100">
                      <option value="INR">INR</option>
                      <option value="USD">USD</option>
                      <option value="EUR">EUR</option>
                    </select>
                  </label>
                  <label class="block">
                    <span class="mb-1 block text-sm font-semibold text-slate-700">Preferred language</span>
                    <select formControlName="preferredLanguageCode" class="h-11 w-full rounded-md border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100">
                      <option value="en-IN">English</option>
                      <option value="mr-IN">Marathi</option>
                    </select>
                  </label>
                </div>

                <fieldset class="mt-6">
                  <legend class="text-sm font-black text-slate-900">Notifications</legend>
                  <div class="mt-3 grid gap-3 sm:grid-cols-2">
                    <label class="flex items-center gap-3 text-sm font-semibold text-slate-700">
                      <input type="checkbox" formControlName="allowEmail" class="h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500" />
                      Email
                    </label>
                    <label class="flex items-center gap-3 text-sm font-semibold text-slate-700">
                      <input type="checkbox" formControlName="allowSms" class="h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500" />
                      SMS
                    </label>
                    <label class="flex items-center gap-3 text-sm font-semibold text-slate-700">
                      <input type="checkbox" formControlName="allowWhatsApp" class="h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500" />
                      WhatsApp
                    </label>
                    <label class="flex items-center gap-3 text-sm font-semibold text-slate-700">
                      <input type="checkbox" formControlName="allowPush" class="h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500" />
                      Push
                    </label>
                    <label class="flex items-center gap-3 text-sm font-semibold text-slate-700">
                      <input type="checkbox" formControlName="bookingUpdates" class="h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500" />
                      Booking updates
                    </label>
                    <label class="flex items-center gap-3 text-sm font-semibold text-slate-700">
                      <input type="checkbox" formControlName="paymentUpdates" class="h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500" />
                      Payment updates
                    </label>
                    <label class="flex items-center gap-3 text-sm font-semibold text-slate-700">
                      <input type="checkbox" formControlName="marketingMessages" class="h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500" />
                      Offers
                    </label>
                  </div>
                </fieldset>

                <button
                  type="submit"
                  [disabled]="saving()"
                  class="mt-6 rounded-md bg-teal-600 px-5 py-3 text-sm font-bold text-white shadow-lg shadow-teal-700/20 disabled:cursor-not-allowed disabled:bg-slate-400 disabled:shadow-none"
                >
                  {{ saving() ? 'Saving...' : 'Save profile' }}
                </button>
              </form>
            </div>
          }
        }
      </div>
    </section>
  `,
})
export class ProfileComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly customerProfile = inject(CustomerProfileService);

  readonly profile = signal<CustomerProfile | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly saved = signal(false);
  readonly error = signal('');
  readonly form = this.fb.nonNullable.group({
    firstName: ['', Validators.required],
    lastName: [''],
    email: ['', Validators.email],
    mobileNumber: ['', Validators.required],
    preferredCurrency: ['INR', [Validators.required, Validators.minLength(3), Validators.maxLength(3)]],
    preferredLanguageCode: ['en-IN', Validators.required],
    allowEmail: [true],
    allowSms: [true],
    allowWhatsApp: [true],
    allowPush: [true],
    bookingUpdates: [true],
    paymentUpdates: [true],
    marketingMessages: [false],
  });

  ngOnInit() {
    forkJoin({
      profile: this.customerProfile.getProfile(),
      preferences: this.customerProfile.notificationPreferences(),
    }).pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: ({ profile, preferences }) => {
          this.profile.set(profile);
          this.patchForm(profile, preferences);
        },
        error: err => this.error.set(this.loadErrorMessage(err)),
      });
  }

  save() {
    this.error.set('');
    this.saved.set(false);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error.set('Complete the required profile fields.');
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    forkJoin({
      profile: this.customerProfile.updateProfile({
        firstName: value.firstName,
        lastName: value.lastName,
        email: value.email,
        mobileNumber: value.mobileNumber,
        preferredCurrency: value.preferredCurrency,
        address: this.profile()?.address ?? null,
      }),
      language: this.customerProfile.updateLanguage({ preferredLanguageCode: value.preferredLanguageCode }),
      preferences: this.customerProfile.updateNotificationPreferences({
        allowEmail: value.allowEmail,
        allowSms: value.allowSms,
        allowWhatsApp: value.allowWhatsApp,
        allowPush: value.allowPush,
        bookingUpdates: value.bookingUpdates,
        paymentUpdates: value.paymentUpdates,
        marketingMessages: value.marketingMessages,
        preferredLanguageCode: value.preferredLanguageCode,
      }),
    }).pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: ({ profile, language, preferences }) => {
          const updatedProfile = {
            ...profile,
            preferredLanguageCode: language.preferredLanguageCode ?? preferences.preferredLanguageCode,
          };
          this.profile.set(updatedProfile);
          this.patchForm(updatedProfile, preferences);
          this.saved.set(true);
        },
        error: err => this.error.set(this.saveErrorMessage(err)),
      });
  }

  initial(value?: string | null) {
    return (value?.trim()[0] ?? '').toUpperCase();
  }

  displayName() {
    const current = this.profile();
    return [current?.firstName, current?.lastName].filter(Boolean).join(' ') || current?.email || 'Customer';
  }

  private patchForm(profile: CustomerProfile, preferences: CustomerNotificationPreferences) {
    this.form.patchValue({
      firstName: profile.firstName ?? '',
      lastName: profile.lastName ?? '',
      email: profile.email ?? '',
      mobileNumber: profile.mobileNumber ?? '',
      preferredCurrency: profile.preferredCurrency || 'INR',
      preferredLanguageCode: profile.preferredLanguageCode || preferences.preferredLanguageCode || 'en-IN',
      allowEmail: preferences.allowEmail,
      allowSms: preferences.allowSms,
      allowWhatsApp: preferences.allowWhatsApp,
      allowPush: preferences.allowPush,
      bookingUpdates: preferences.bookingUpdates,
      paymentUpdates: preferences.paymentUpdates,
      marketingMessages: preferences.marketingMessages,
    });
  }

  private loadErrorMessage(err: unknown) {
    if (err instanceof HttpErrorResponse && (err.status === 401 || err.status === 403)) {
      return 'Please sign in again to view your profile.';
    }

    return 'Unable to load profile. Please try again.';
  }

  private saveErrorMessage(err: unknown) {
    if (err instanceof HttpErrorResponse) {
      if (err.status === 401 || err.status === 403) {
        return 'Please sign in again to update your profile.';
      }

      if (typeof err.error?.message === 'string') {
        return err.error.message;
      }

      if (typeof err.error?.error === 'string') {
        return err.error.error;
      }
    }

    return 'Unable to save profile. Please try again.';
  }
}
