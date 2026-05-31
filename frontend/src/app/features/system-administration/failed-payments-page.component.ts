import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { FailedPayment } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-failed-payments-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>{{ t('nav.failed-payments', 'Failed Payments') }}</h4>
        <input type="text" [(ngModel)]="hotelId" [placeholder]="t('systemAdmin.placeholder.hotelId', 'Hotel ID')" (keyup.enter)="applyFilters()" />
        <button type="button" (click)="applyFilters()">{{ t('systemAdmin.action.apply', 'Apply') }}</button>
      </div>
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <table class="system-admin-table">
        <thead><tr><th>{{ t('systemAdmin.column.paidOn', 'Paid On') }}</th><th>{{ t('systemAdmin.column.booking', 'Booking') }}</th><th>{{ t('systemAdmin.column.guest', 'Guest') }}</th><th>{{ t('systemAdmin.column.type', 'Type') }}</th><th>{{ t('systemAdmin.column.amount', 'Amount') }}</th><th>{{ t('systemAdmin.column.reference', 'Reference') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr></thead>
        <tbody>
          @for (item of items; track item.paymentId) {
            <tr>
              <td>{{ item.paidOnUtc ? (item.paidOnUtc | date: 'short') : '-' }}</td>
              <td>{{ item.bookingNumber }}</td>
              <td>{{ item.guestName }}</td>
              <td>{{ item.paymentType }}</td>
              <td>{{ item.currencyCode }} {{ item.paymentAmount | number: '1.2-2' }}</td>
              <td>{{ item.transactionReference || item.receiptNumber || '-' }}</td>
              <td><button type="button" (click)="retry(item)">{{ t('systemAdmin.action.retry', 'Retry') }}</button></td>
            </tr>
          } @empty {
            <tr><td colspan="7">{{ t('systemAdmin.failedPayments.empty', 'No failed payments found.') }}</td></tr>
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
  private readonly translations = inject(TranslationService);
  items: FailedPayment[] = [];
  hotelId = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  errorMessage = '';

  ngOnInit() {
    this.errorMessage = this.t('systemAdmin.failedPayments.hotelRequired', 'Enter a hotel ID to view failed payments.');
  }

  load() {
    this.errorMessage = '';
    if (!this.hotelId.trim()) {
      this.items = [];
      this.totalCount = 0;
      this.errorMessage = this.t('systemAdmin.failedPayments.hotelRequired', 'Enter a hotel ID to view failed payments.');
      return;
    }

    this.api.listFailedPayments({ hotelId: this.hotelId || undefined, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.items = result.items;
        this.totalCount = result.totalCount;
      },
      error: error => this.errorMessage = this.api.standardErrorMessage(error, this.t('systemAdmin.failedPayments.hotelFilterRequired', 'Failed payments require a hotel filter.')),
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
    const reason = window.prompt(this.t('systemAdmin.prompt.retryReason', 'Retry reason'));
    if (!reason?.trim()) return;
    this.api.retryFailedPayment(item.paymentId, { hotelId: this.hotelId || undefined, reason }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
