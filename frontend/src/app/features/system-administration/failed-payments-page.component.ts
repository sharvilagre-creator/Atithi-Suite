import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { FailedPayment } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-failed-payments-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Failed Payments</h4>
        <input type="text" [(ngModel)]="hotelId" placeholder="Hotel ID" (keyup.enter)="applyFilters()" />
        <button type="button" (click)="applyFilters()">Apply</button>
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
      <app-amenity-pager
        [length]="totalCount"
        [pageIndex]="page - 1"
        [pageSize]="pageSize"
        [pageSizeOptions]="[20, 50, 100]"
        [enableExport]="false"
        (page)="changePage($event)"
      />
    </section>
  `,
})
export class FailedPaymentsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  items: FailedPayment[] = [];
  hotelId = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  errorMessage = '';

  ngOnInit() {
    this.errorMessage = 'Enter a hotel ID to view failed payments.';
  }

  load() {
    this.errorMessage = '';
    if (!this.hotelId.trim()) {
      this.items = [];
      this.totalCount = 0;
      this.errorMessage = 'Enter a hotel ID to view failed payments.';
      return;
    }

    this.api.listFailedPayments({ hotelId: this.hotelId || undefined, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.items = result.items;
        this.totalCount = result.totalCount;
      },
      error: error => this.errorMessage = this.api.standardErrorMessage(error, 'Failed payments require a hotel filter.'),
    });
  }

  applyFilters() {
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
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
