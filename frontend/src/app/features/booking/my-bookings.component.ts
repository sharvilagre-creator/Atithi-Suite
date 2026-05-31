import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { BookingStatus } from '../../core/models/booking.model';
import { CustomerBookingApiService } from '../../core/services/customer-booking-api.service';
import { BookingCardComponent } from '../../shared/components/booking-card/booking-card.component';
import { isCustomerAuthError, statusLabel, toBookingViewModel, type CustomerBookingViewModel } from './customer-booking-view-model';

type BookingTab = BookingStatus | 'All';

@Component({
  selector: 'app-my-bookings',
  standalone: true,
  imports: [RouterLink, BookingCardComponent],
  template: `
    <section class="bg-slate-50 pb-8 pt-28">
      <div class="mx-auto max-w-6xl px-4 sm:px-6 lg:px-8">
        <div class="mb-6 flex flex-wrap items-end justify-between gap-4">
          <div>
            <p class="text-sm font-bold uppercase tracking-wide text-teal-700">Account</p>
            <h1 class="mt-1 text-3xl font-black text-slate-950">My bookings</h1>
            <p class="mt-2 text-sm text-slate-600">View confirmations, download invoices, and cancel eligible bookings.</p>
          </div>
          <a routerLink="/hotels/search" class="rounded-lg bg-teal-600 px-5 py-3 text-sm font-bold text-white shadow-lg shadow-teal-700/20">Book another stay</a>
        </div>

        <div class="mb-5 flex gap-2 overflow-x-auto rounded-2xl border border-slate-200 bg-white p-2 shadow-sm">
          @for (tab of tabs; track tab) {
            <button type="button" (click)="setTab(tab)" class="rounded-xl px-4 py-2 text-sm font-bold transition" [class]="activeTab() === tab ? 'bg-teal-600 text-white' : 'text-slate-600 hover:bg-slate-50'">
              {{ label(tab) }}
            </button>
          }
        </div>

        @if (error()) {
          <div class="mb-5 rounded-2xl border border-rose-200 bg-rose-50 p-5 text-sm font-bold text-rose-800">
            {{ error() }}
          </div>
        }

        @if (loading()) {
          <div class="grid gap-4">
            @for (item of [1,2,3]; track item) {
              <div class="h-56 animate-pulse rounded-2xl bg-slate-200"></div>
            }
          </div>
        } @else {
          <div class="grid gap-4">
            @for (booking of bookings(); track booking.bookingId) {
              <app-booking-card [booking]="booking" (cancel)="cancelBooking($event)" />
            } @empty {
              <div class="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
                <h2 class="text-2xl font-black text-slate-950">No bookings here</h2>
                <p class="mt-2 text-sm text-slate-600">Confirmed and cancelled bookings will appear in this account view.</p>
                <a routerLink="/" class="mt-6 inline-flex rounded-lg bg-teal-600 px-5 py-3 text-sm font-bold text-white">Find a stay</a>
              </div>
            }
          </div>
          @if (totalCount() > pageSize) {
            <div class="mt-5 flex items-center justify-between rounded-2xl border border-slate-200 bg-white p-4 text-sm font-bold text-slate-700">
              <button type="button" (click)="previousPage()" [disabled]="page() === 1" class="rounded-lg border border-slate-200 px-4 py-2 disabled:cursor-not-allowed disabled:opacity-50">Previous</button>
              <span>Page {{ page() }} of {{ totalPages() }}</span>
              <button type="button" (click)="nextPage()" [disabled]="page() >= totalPages()" class="rounded-lg border border-slate-200 px-4 py-2 disabled:cursor-not-allowed disabled:opacity-50">Next</button>
            </div>
          }
        }
      </div>
    </section>
  `,
})
export class MyBookingsComponent implements OnInit {
  private readonly customerBookingApi = inject(CustomerBookingApiService);

  readonly tabs: BookingTab[] = ['All', 'Confirmed', 'PendingPayment', 'Cancelled', 'Refunded'];
  readonly activeTab = signal<BookingTab>('All');
  readonly bookings = signal<CustomerBookingViewModel[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly page = signal(1);
  readonly pageSize = 5;
  readonly totalCount = signal(0);

  ngOnInit() {
    this.loadBookings();
  }

  setTab(tab: BookingTab) {
    this.activeTab.set(tab);
    this.page.set(1);
    this.loadBookings();
  }

  loadBookings() {
    this.loading.set(true);
    this.error.set(null);
    this.customerBookingApi.listBookings({
      status: this.activeTab() === 'All' ? null : this.activeTab(),
      page: this.page(),
      pageSize: this.pageSize,
    }).subscribe({
      next: result => {
        this.bookings.set(result.items.map(toBookingViewModel));
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: error => {
        this.bookings.set([]);
        this.totalCount.set(0);
        this.loading.set(false);
        this.error.set(isCustomerAuthError(error)
          ? 'Sign in with your customer account to view your bookings.'
          : 'We could not load your bookings. Please try again.');
      },
    });
  }

  cancelBooking(bookingId: string) {
    this.error.set(`Open booking ${bookingId} to review cancellation options.`);
  }

  previousPage() {
    if (this.page() <= 1) return;
    this.page.update(value => value - 1);
    this.loadBookings();
  }

  nextPage() {
    if (this.page() >= this.totalPages()) return;
    this.page.update(value => value + 1);
    this.loadBookings();
  }

  totalPages() {
    return Math.max(1, Math.ceil(this.totalCount() / this.pageSize));
  }

  label(tab: BookingTab) {
    return statusLabel(tab);
  }
}
