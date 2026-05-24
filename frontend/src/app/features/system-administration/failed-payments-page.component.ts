import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { FailedPayment } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';

@Component({
  selector: 'app-failed-payments-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Failed Payments</h4>
        <input type="text" [(ngModel)]="hotelId" placeholder="Hotel ID" (keyup.enter)="load()" />
        <button type="button" (click)="load()">Apply</button>
      </div>
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <table class="system-admin-table">
        <thead><tr><th>Paid On</th><th>Booking</th><th>Guest</th><th>Type</th><th>Amount</th><th>Reference</th><th>Actions</th></tr></thead>
        <tbody>
          @for (item of items; track item.paymentId) {
            <tr>
              <td>{{ item.paidOnUtc ? (item.paidOnUtc | date: 'short') : '-' }}</td>
              <td>{{ item.bookingNumber }}</td>
              <td>{{ item.guestName }}</td>
              <td>{{ item.paymentType }}</td>
              <td>{{ item.currencyCode }} {{ item.paymentAmount | number: '1.2-2' }}</td>
              <td>{{ item.transactionReference || item.receiptNumber || '-' }}</td>
              <td><button type="button" (click)="retry(item)">Retry</button></td>
            </tr>
          } @empty {
            <tr><td colspan="7">No failed payments found.</td></tr>
          }
        </tbody>
      </table>
    </section>
  `,
})
export class FailedPaymentsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  items: FailedPayment[] = [];
  hotelId = '';
  errorMessage = '';

  ngOnInit() {
    this.errorMessage = 'Enter a hotel ID to view failed payments.';
  }

  load() {
    this.errorMessage = '';
    if (!this.hotelId.trim()) {
      this.items = [];
      this.errorMessage = 'Enter a hotel ID to view failed payments.';
      return;
    }

    this.api.listFailedPayments({ hotelId: this.hotelId || undefined, page: 1, pageSize: 25 }).subscribe({
      next: result => this.items = result.items,
      error: error => this.errorMessage = this.api.standardErrorMessage(error, 'Failed payments require a hotel filter.'),
    });
  }

  retry(item: FailedPayment) {
    const reason = window.prompt('Retry reason');
    if (!reason?.trim()) return;
    this.api.retryFailedPayment(item.paymentId, { hotelId: this.hotelId || undefined, reason }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }
}
