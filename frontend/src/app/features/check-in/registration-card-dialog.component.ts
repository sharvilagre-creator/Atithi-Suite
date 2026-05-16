import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';
import type { RegistrationCard } from '../../core/models/check-in.model';

@Component({
  selector: 'app-registration-card-dialog',
  standalone: true,
  imports: [CommonModule],
  template: `
    <section class="registration-card" *ngIf="card">
      <header>
        <h2>{{ card.hotelName }}</h2>
        <p>{{ card.hotelAddress }}</p>
      </header>
      <dl>
        <div><dt>Booking</dt><dd>{{ card.bookingNumber }}</dd></div>
        <div><dt>Guest</dt><dd>{{ card.guestName }}</dd></div>
        <div><dt>Mobile</dt><dd>{{ card.mobileNumber || '-' }}</dd></div>
        <div><dt>Document</dt><dd>{{ card.documentType || '-' }} {{ card.documentNumber || '' }}</dd></div>
        <div><dt>Room</dt><dd>{{ card.roomNumbers }}</dd></div>
        <div><dt>Room Type</dt><dd>{{ card.roomTypeNames }}</dd></div>
        <div><dt>Check-in</dt><dd>{{ card.actualCheckInOnUtc | date: 'short' }}</dd></div>
        <div><dt>Checkout</dt><dd>{{ card.checkoutDate | date: 'mediumDate' }}</dd></div>
        <div><dt>Guests</dt><dd>{{ card.adults }} adults, {{ card.children }} children</dd></div>
        <div><dt>Balance</dt><dd>{{ card.balanceAmount | currency: card.currencyCode }}</dd></div>
      </dl>
      <p class="terms">{{ card.termsAndConditions }}</p>
    </section>
  `,
  styles: [`
    .registration-card { display: grid; gap: 1rem; padding: 1rem; color: #172033; background: #fff; }
    h2 { margin: 0; font-size: 1.4rem; }
    header p, .terms { margin: 0; color: #5b6475; }
    dl { display: grid; grid-template-columns: repeat(auto-fit, minmax(12rem, 1fr)); gap: .75rem; margin: 0; }
    dt { color: #5b6475; font-size: .78rem; }
    dd { margin: .2rem 0 0; font-weight: 600; }
  `],
})
export class RegistrationCardDialogComponent {
  @Input() card: RegistrationCard | null = null;
}
