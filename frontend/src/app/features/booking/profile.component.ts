import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import type { CustomerProfile } from '../../core/models/user.model';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [DatePipe, ReactiveFormsModule],
  template: `
    <section class="bg-slate-50 py-8">
      <div class="mx-auto max-w-5xl px-4 sm:px-6 lg:px-8">
        <div class="mb-6">
          <p class="text-sm font-bold uppercase tracking-wide text-teal-700">Account</p>
          <h1 class="mt-1 text-3xl font-black text-slate-950">Profile</h1>
          <p class="mt-2 text-sm text-slate-600">Manage traveller details used during checkout.</p>
        </div>

        @if (loading()) {
          <div class="h-96 animate-pulse rounded-3xl bg-slate-200"></div>
        } @else if (profile()) {
          <div class="grid gap-6 lg:grid-cols-[320px_1fr]">
            <aside class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm lg:self-start">
              <div class="grid h-20 w-20 place-items-center rounded-2xl bg-teal-600 text-3xl font-black text-white">
                {{ profile()!.firstName[0] }}{{ profile()!.lastName[0] }}
              </div>
              <h2 class="mt-4 text-2xl font-black text-slate-950">{{ profile()!.firstName }} {{ profile()!.lastName }}</h2>
              <p class="mt-1 text-sm text-slate-500">Member since {{ profile()!.memberSince | date:'MMM yyyy' }}</p>
              <div class="mt-5 grid gap-3 rounded-2xl bg-slate-50 p-4 text-sm">
                <div class="flex justify-between">
                  <span class="text-slate-500">Tier</span>
                  <span class="font-bold text-slate-900">{{ profile()!.loyaltyTier }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Upcoming trips</span>
                  <span class="font-bold text-slate-900">{{ profile()!.upcomingTrips }}</span>
                </div>
                <div class="flex justify-between">
                  <span class="text-slate-500">Payment</span>
                  <span class="font-bold text-slate-900">{{ profile()!.savedPaymentLabel }}</span>
                </div>
              </div>
            </aside>

            <form [formGroup]="form" (ngSubmit)="save()" class="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
              <h2 class="text-xl font-black text-slate-950">Traveller information</h2>
              <div class="mt-5 grid gap-4 sm:grid-cols-2">
                <label class="block">
                  <span class="mb-1 block text-sm font-semibold text-slate-700">First name</span>
                  <input formControlName="firstName" class="h-11 w-full rounded-lg border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                </label>
                <label class="block">
                  <span class="mb-1 block text-sm font-semibold text-slate-700">Last name</span>
                  <input formControlName="lastName" class="h-11 w-full rounded-lg border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                </label>
                <label class="block">
                  <span class="mb-1 block text-sm font-semibold text-slate-700">Email</span>
                  <input formControlName="email" type="email" class="h-11 w-full rounded-lg border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                </label>
                <label class="block">
                  <span class="mb-1 block text-sm font-semibold text-slate-700">Phone</span>
                  <input formControlName="phone" class="h-11 w-full rounded-lg border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100" />
                </label>
                <label class="block">
                  <span class="mb-1 block text-sm font-semibold text-slate-700">Preferred currency</span>
                  <select formControlName="preferredCurrency" class="h-11 w-full rounded-lg border border-slate-200 px-3 text-sm outline-none focus:border-teal-600 focus:ring-4 focus:ring-teal-100">
                    <option value="INR">INR</option>
                    <option value="USD">USD</option>
                    <option value="EUR">EUR</option>
                  </select>
                </label>
              </div>
              @if (saved()) {
                <p class="mt-4 rounded-xl bg-emerald-50 px-4 py-3 text-sm font-semibold text-emerald-700">Profile saved for this demo session.</p>
              }
              <button type="submit" class="mt-6 rounded-lg bg-teal-600 px-5 py-3 text-sm font-bold text-white shadow-lg shadow-teal-700/20">Save profile</button>
            </form>
          </div>
        }
      </div>
    </section>
  `,
})
export class ProfileComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly customerBooking = inject(CustomerBookingMockService);

  readonly profile = signal<CustomerProfile | null>(null);
  readonly loading = signal(true);
  readonly saved = signal(false);
  readonly form = this.fb.nonNullable.group({
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phone: ['', Validators.required],
    preferredCurrency: ['INR', Validators.required],
  });

  ngOnInit() {
    this.customerBooking.getProfile().subscribe(profile => {
      this.profile.set(profile);
      this.form.patchValue(profile);
      this.loading.set(false);
    });
  }

  save() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saved.set(true);
  }
}
