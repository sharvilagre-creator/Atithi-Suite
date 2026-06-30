import { Component, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import type { Booking } from '../../core/models/customer-hotel.model';
import type { CustomerPaymentSession } from '../../core/models/customer-api.model';
import { BookingSummaryComponent } from '../../shared/components/booking-summary/booking-summary.component';
import { PriceBreakdownComponent } from '../../shared/components/price-breakdown/price-breakdown.component';

@Component({
  selector: 'app-booking',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, BookingSummaryComponent, PriceBreakdownComponent],
  template: `
    <section class="bg-[#15110e] px-5 pb-16 pt-32 text-white sm:px-8 lg:px-10 lg:pt-40">
      <div class="mx-auto max-w-[1420px]">
        <p class="text-sm font-black uppercase text-[#ff8a2a]">Secure checkout</p>
        <h1 class="mt-3 max-w-4xl text-4xl font-black uppercase leading-tight sm:text-6xl">Complete your booking</h1>
      </div>
    </section>

    <section class="bg-[#f7f3ee] px-5 py-16 sm:px-8 lg:px-10">
      <div class="mx-auto max-w-[1420px]">
        @if (!draft()) {
          <div class="border border-dashed border-[#d9cec2] bg-white p-12 text-center shadow-[0_18px_50px_rgba(32,22,16,.08)]">
            <h2 class="text-3xl font-black uppercase text-[#1d1a17]">Choose a room first</h2>
            <p class="mx-auto mt-3 max-w-xl text-sm leading-7 text-[#62574f]">Your selected room, stay dates, and price summary will appear here after you choose accommodation.</p>
            <a routerLink="/accommodation" class="mt-6 inline-flex bg-[#ff8a2a] px-6 py-3 text-sm font-black uppercase text-black">Browse rooms</a>
          </div>
        } @else {
          <div class="grid gap-7 lg:grid-cols-[1fr_390px] lg:items-start">
            <form [formGroup]="form" (ngSubmit)="submit()" class="grid gap-7">
              <section class="border border-[#eadfd4] bg-white p-6 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
                <div class="flex flex-wrap items-center justify-between gap-3">
                  <h2 class="text-2xl font-black uppercase text-[#1d1a17]">Selected rooms</h2>
                  <a [routerLink]="['/booking-search']" [queryParams]="searchQuery()" class="border border-[#1d1a17] px-4 py-2 text-xs font-black uppercase text-[#1d1a17] transition hover:bg-[#1d1a17] hover:text-white">Add another room</a>
                </div>
                <div class="mt-5 grid gap-3">
                  @for (line of roomLines(); track line.lineId) {
                    <div class="grid gap-3 border border-[#eadfd4] bg-[#fbf8f4] p-4 sm:grid-cols-[1fr_auto] sm:items-center">
                      <div>
                        <p class="text-sm font-black text-[#1d1a17]">{{ line.roomTypeName }}</p>
                        <p class="mt-1 text-xs font-bold text-[#73685e]">
                          {{ line.rooms }} {{ line.rooms === 1 ? 'room' : 'rooms' }} - {{ line.adults + (line.children ?? 0) }} {{ line.adults + (line.children ?? 0) === 1 ? 'guest' : 'guests' }}
                        </p>
                        @if (line.ratePlanName) {
                          <p class="mt-1 text-xs font-black uppercase text-[#ff8a2a]">Rate plan: {{ line.ratePlanName }}</p>
                        }
                      </div>
                      @if (roomLines().length > 1) {
                        <button type="button" (click)="removeRoomLine(line.lineId)" class="h-10 border border-red-200 px-4 text-xs font-black uppercase text-red-700 transition hover:bg-red-50">Remove</button>
                      }
                    </div>
                  }
                </div>
              </section>

              <section class="border border-[#eadfd4] bg-white p-6 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
                <h2 class="text-2xl font-black uppercase text-[#1d1a17]">Guest details</h2>
                <div class="mt-5 grid gap-4 sm:grid-cols-2">
                  <label class="grid gap-2">
                    <span class="text-xs font-black uppercase text-[#73685e]">First name</span>
                    <input formControlName="firstName" type="text" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]" />
                    @if (form.controls.firstName.invalid && form.controls.firstName.touched) {
                      <span class="text-xs font-bold text-red-700">First name is required.</span>
                    }
                  </label>
                  <label class="grid gap-2">
                    <span class="text-xs font-black uppercase text-[#73685e]">Last name</span>
                    <input formControlName="lastName" type="text" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]" />
                    @if (form.controls.lastName.invalid && form.controls.lastName.touched) {
                      <span class="text-xs font-bold text-red-700">Last name is required.</span>
                    }
                  </label>
                  <label class="grid gap-2">
                    <span class="text-xs font-black uppercase text-[#73685e]">Email</span>
                    <input formControlName="email" type="email" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]" />
                    @if (form.controls.email.invalid && form.controls.email.touched) {
                      <span class="text-xs font-bold text-red-700">Enter a valid email.</span>
                    }
                  </label>
                  <label class="grid gap-2">
                    <span class="text-xs font-black uppercase text-[#73685e]">Phone</span>
                    <input formControlName="phone" type="tel" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]" />
                    @if (form.controls.phone.invalid && form.controls.phone.touched) {
                      <span class="text-xs font-bold text-red-700">Phone is required.</span>
                    }
                  </label>
                </div>

                <label class="mt-4 grid gap-2">
                  <span class="text-xs font-black uppercase text-[#73685e]">Special requests</span>
                  <textarea formControlName="specialRequests" rows="4" placeholder="Early check-in, anniversary setup, high floor" class="border border-[#d9cec2] bg-[#fbf8f4] px-3 py-3 outline-none placeholder:text-[#a79a8e] focus:border-[#ff8a2a]"></textarea>
                </label>
              </section>

              <section class="border border-[#eadfd4] bg-white p-6 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
                <h2 class="text-2xl font-black uppercase text-[#1d1a17]">Promo and payment</h2>
                <div class="mt-5 grid gap-5 lg:grid-cols-[.7fr_1.3fr]">
                  <label class="grid gap-2">
                    <span class="text-xs font-black uppercase text-[#73685e]">Promo code</span>
                    <input formControlName="promoCode" (input)="couponCode.set(inputValue($event))" type="text" placeholder="SUNSET10" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 uppercase outline-none placeholder:text-[#a79a8e] focus:border-[#ff8a2a]" />
                  </label>

                  <div>
                    <span class="text-xs font-black uppercase text-[#73685e]">Payment method</span>
                    <div class="mt-2 grid gap-3 sm:grid-cols-3">
                      @for (method of paymentMethods; track method) {
                        <label class="flex cursor-pointer items-center gap-2 border border-[#d9cec2] bg-[#fbf8f4] px-4 py-3 text-sm font-black text-[#1d1a17] has-[:checked]:border-[#ff8a2a] has-[:checked]:bg-[#fff1e5]">
                          <input type="radio" formControlName="paymentMethod" [value]="method" class="accent-[#ff8a2a]" />
                          <span>{{ method }}</span>
                        </label>
                      }
                    </div>
                  </div>
                </div>

                <label class="mt-5 flex items-start gap-3 border border-[#eadfd4] bg-[#fbf8f4] p-4 text-sm font-bold text-[#1d1a17]">
                  <input type="checkbox" formControlName="termsAccepted" class="mt-1 accent-[#ff8a2a]" />
                  <span>I accept the booking terms, cancellation policy, and payment conditions for this stay.</span>
                </label>
                @if (form.controls.termsAccepted.invalid && form.controls.termsAccepted.touched) {
                  <p class="mt-2 text-xs font-bold text-red-700">Accept the booking terms to continue.</p>
                }
              </section>

              @if (error()) {
                <div class="border border-red-200 bg-red-50 px-4 py-3 text-sm font-bold text-red-700">{{ error() }}</div>
              }

              <button type="submit" [disabled]="loading()" class="min-h-12 bg-[#ff8a2a] px-6 py-4 text-sm font-black uppercase text-black transition hover:bg-[#ffa051] disabled:cursor-wait disabled:opacity-60">
                @if (loading()) { Confirming booking... } @else { Confirm booking }
              </button>
            </form>

            <aside class="grid gap-5 lg:sticky lg:top-28">
              <app-booking-summary [draft]="draft()!" />
              <app-price-breakdown [draft]="draft()!" [couponCode]="couponCode()" />
            </aside>
          </div>
        }
      </div>
    </section>
  `,
})
export class BookingComponent {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly bookingDraftService = inject(BookingDraftService);
  private readonly hotelService = inject(LuxuryHotelService);
  private readonly customerApi = inject(CustomerBookingApiService);

  readonly draft = this.bookingDraftService.draft;
  readonly couponCode = signal('');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly paymentMethods = ['Online payment', 'UPI', 'Pay at hotel'];

  readonly roomLines = computed(() => {
    const draft = this.draft();
    if (!draft) return [];
    return draft.roomLines?.length
      ? draft.roomLines
      : [{
          lineId: draft.roomTypeId,
          roomTypeId: draft.roomTypeId,
          roomTypeName: draft.roomTypeName,
          ratePlanId: draft.ratePlanId,
          ratePlanName: draft.ratePlanName,
          rooms: Math.max(1, Number(draft.rooms || 1)),
          adults: Math.max(1, Number(draft.guestCount || 1) - Number(draft.children || 0)),
          children: Math.max(0, Number(draft.children || 0)),
          basePricePerNight: draft.basePricePerNight,
        }];
  });

  readonly form = this.fb.nonNullable.group({
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phone: ['', Validators.required],
    specialRequests: [''],
    promoCode: [''],
    paymentMethod: ['Online payment', Validators.required],
    termsAccepted: [false, Validators.requiredTrue],
  });

  constructor() {
    const draft = this.draft();
    if (draft?.promoCode) {
      this.form.controls.promoCode.setValue(draft.promoCode);
      this.couponCode.set(draft.promoCode);
    }
  }

  inputValue(event: Event) {
    return (event.target as HTMLInputElement).value;
  }

  removeRoomLine(lineId: string) {
    this.bookingDraftService.removeRoomLine(lineId);
  }

  searchQuery() {
    const draft = this.draft();
    return draft
      ? {
          destination: draft.location?.split(',').pop()?.trim() || 'Mumbai',
          checkIn: draft.checkIn,
          checkOut: draft.checkOut,
          guests: Math.max(1, draft.guestCount || 1),
          rooms: 1,
          promoCode: draft.promoCode || '',
        }
      : {};
  }

  submit() {
    const draft = this.draft();
    if (!draft) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    const value = this.form.getRawValue();
    this.hotelService
      .createBooking(
        draft,
        {
          firstName: value.firstName,
          lastName: value.lastName,
          email: value.email,
          phone: value.phone,
          specialRequests: value.specialRequests,
        },
        value.paymentMethod,
        [],
        value.promoCode,
        value.termsAccepted
      )
      .subscribe({
        next: booking => void this.handleCreatedBooking(booking),
        error: error => {
          this.error.set(this.bookingErrorMessage(error));
          this.loading.set(false);
        },
      });
  }

  private async handleCreatedBooking(booking: Booking) {
    this.bookingDraftService.clear();
    const session = booking.paymentSession;
    if (session) {
      const opened = session.checkoutOptions
        ? await this.openGatewayCheckout(booking, session)
        : false;
      this.loading.set(false);
      if (!opened) {
        await this.navigateToConfirmation(booking, session, 'pending');
      }
      return;
    }

    this.loading.set(false);
    await this.navigateToConfirmation(booking, null, null);
  }

  private async openGatewayCheckout(booking: Booking, session: CustomerPaymentSession) {
    const checkout = session.checkoutOptions;
    if (!checkout || !(await this.loadRazorpayScript()) || !window.Razorpay) {
      return false;
    }

    const widget = new window.Razorpay({
      key: checkout.key,
      amount: checkout.amountInSubUnits ?? session.amountInSubUnits,
      currency: checkout.currencyCode ?? session.currencyCode,
      name: checkout.name,
      description: checkout.description,
      order_id: checkout.orderId,
      prefill: checkout.prefill,
      handler: response => {
        void this.confirmGatewayPayment(booking, session, response);
      },
      modal: {
        ondismiss: () => {
          void this.navigateToConfirmation(booking, session, 'pending');
        },
      },
    });
    widget.on?.('payment.failed', () => {
      void this.navigateToConfirmation(booking, session, 'failed');
    });
    widget.open();
    return true;
  }

  private async confirmGatewayPayment(booking: Booking, session: CustomerPaymentSession, response: RazorpayPaymentResponse) {
    this.customerApi.confirmPayment(booking.bookingId, {
      paymentSessionId: session.paymentSessionId,
      providerPaymentId: response.razorpay_payment_id ?? null,
      providerOrderId: response.razorpay_order_id ?? session.gatewayOrderId ?? null,
      providerSignature: response.razorpay_signature ?? null,
    }).subscribe({
      next: () => {
        void this.navigateToConfirmation(booking, session, 'verifying');
      },
      error: () => {
        void this.navigateToConfirmation(booking, session, 'pending');
      },
    });
  }

  private navigateToConfirmation(booking: Booking, session: CustomerPaymentSession | null, payment?: string | null) {
    const queryParams = session
      ? { paymentSessionId: session.paymentSessionId, payment: payment ?? 'verifying' }
      : undefined;
    return queryParams
      ? this.router.navigate(['/bookings/confirmation', booking.bookingId], { queryParams })
      : this.router.navigate(['/bookings/confirmation', booking.bookingId]);
  }

  private loadRazorpayScript() {
    if (window.Razorpay) return Promise.resolve(true);

    const existing = document.querySelector<HTMLScriptElement>('script[data-razorpay-checkout="true"]');
    if (existing) {
      return new Promise<boolean>(resolve => {
        existing.addEventListener('load', () => resolve(true), { once: true });
        existing.addEventListener('error', () => resolve(false), { once: true });
      });
    }

    return new Promise<boolean>(resolve => {
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.async = true;
      script.dataset['razorpayCheckout'] = 'true';
      script.addEventListener('load', () => resolve(true), { once: true });
      script.addEventListener('error', () => resolve(false), { once: true });
      document.head.appendChild(script);
    });
  }

  private bookingErrorMessage(error: unknown) {
    if (error instanceof HttpErrorResponse) {
      const message = typeof error.error?.message === 'string' ? error.error.message : null;
      if (message) {
        return message;
      }
    }

    if (error instanceof Error && error.message) {
      return error.message;
    }

    return 'We could not create the payment session. Please check gateway settings and try again.';
  }
}

interface RazorpayWidget {
  open(): void;
  on?(eventName: 'payment.failed', handler: () => void): void;
}

interface RazorpayOptions {
  key: string;
  amount: number;
  currency: string;
  name: string;
  description: string;
  order_id: string;
  prefill: {
    name?: string | null;
    email?: string | null;
    contact?: string | null;
  };
  handler: (response: RazorpayPaymentResponse) => void;
  modal: {
    ondismiss: () => void;
  };
}

interface RazorpayPaymentResponse {
  razorpay_payment_id?: string;
  razorpay_order_id?: string;
  razorpay_signature?: string;
}

declare global {
  interface Window {
    Razorpay?: new (options: RazorpayOptions) => RazorpayWidget;
  }
}
