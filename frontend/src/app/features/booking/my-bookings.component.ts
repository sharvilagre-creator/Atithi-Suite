import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CustomerBookingMockService } from '../../core/services/customer-booking-mock.service';
import type { BookingStatus } from '../../core/models/booking.model';
import type { CustomerBookingSummary } from '../../core/models/customer-booking.model';
import { BookingCardComponent } from '../../shared/components/booking-card/booking-card.component';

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
              {{ tab }}
            </button>
          }
        </div>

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
        }
      </div>
    </section>
  `,
})
export class MyBookingsComponent implements OnInit {
  private readonly customerBooking = inject(CustomerBookingMockService);

  readonly tabs: BookingTab[] = ['All', 'Confirmed', 'Pending', 'Cancelled', 'Refunded'];
  readonly activeTab = signal<BookingTab>('All');
  readonly bookings = signal<CustomerBookingSummary[]>([]);
  readonly loading = signal(true);

  ngOnInit() {
    this.loadBookings();
  }

  setTab(tab: BookingTab) {
    this.activeTab.set(tab);
    this.loadBookings();
  }

  loadBookings() {
    this.loading.set(true);
    this.customerBooking.getBookings(this.activeTab()).subscribe(result => {
      this.bookings.set(result.items);
      this.loading.set(false);
    });
  }

  cancelBooking(bookingId: string) {
    this.customerBooking.cancelBooking(bookingId).subscribe(() => this.loadBookings());
  }
}
