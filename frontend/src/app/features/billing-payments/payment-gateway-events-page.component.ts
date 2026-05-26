import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import type { PaymentGatewayEvent } from '../../core/models/payment-gateway.model';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-payment-gateway-events-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="gateway-page">
      <header class="gateway-page-header">
        <section>
          <span>Billing & Payments</span>
          <h1>Payment Gateway Events</h1>
        </section>
        <strong>{{ totalCount }} events</strong>
      </header>

      <header class="gateway-toolbar">
        <label><span>Provider</span><select [(ngModel)]="filters.providerCode">
          <option value="">All Providers</option>
          <option value="RAZORPAY">Razorpay</option>
          <option value="STRIPE">Stripe</option>
          <option value="CASHFREE">Cashfree</option>
          <option value="PAYU">PayU</option>
        </select></label>
        <label><span>Event Type</span><input [(ngModel)]="filters.eventType" placeholder="payment.captured" (keyup.enter)="search()" /></label>
        <label><span>Processing Status</span><select [(ngModel)]="filters.processingStatus">
          <option value="">All Processing</option>
          @for (status of statuses; track status) {
            <option [value]="status">{{ status }}</option>
          }
        </select></label>
        <label><span>Received From</span><input type="date" [(ngModel)]="filters.dateFrom" /></label>
        <label><span>Received To</span><input type="date" [(ngModel)]="filters.dateTo" /></label>
        <label><span>Gateway Order Id</span><input [(ngModel)]="filters.gatewayOrderId" placeholder="order_xxxxx" (keyup.enter)="search()" /></label>
        <label><span>Gateway Payment Id</span><input [(ngModel)]="filters.gatewayPaymentId" placeholder="pay_xxxxx" (keyup.enter)="search()" /></label>
        <label><span>Booking Number</span><input [(ngModel)]="filters.bookingNumber" placeholder="BK-2026-000101" (keyup.enter)="search()" /></label>
        <section class="toolbar-actions">
          <button type="button" class="primary" (click)="search()">Search</button>
          <button type="button" class="secondary" (click)="clearFilters()">Clear</button>
        </section>
      </header>

      @if (errorMessage) {
        <app-amenity-empty-state title="Unable to load gateway events" [message]="errorMessage" />
      } @else if (!rows.length) {
        <app-amenity-empty-state title="No gateway events found" message="Webhook events will appear here after delivery." />
      } @else {
        <section class="app-list-table-wrap gateway-table-wrap">
          <table class="app-list-table gateway-grid">
            <thead>
              <tr>
                <th>Received On</th>
                <th>Provider</th>
                <th>Event Type</th>
                <th>Gateway Order Id</th>
                <th>Gateway Payment Id</th>
                <th>Booking</th>
                <th>Signature</th>
                <th>Status</th>
                <th>Error</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (row of rows; track row.paymentGatewayEventId) {
                <tr>
                  <td>{{ row.receivedOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td>
                  <td>{{ row.providerName }}</td>
                  <td>{{ row.eventType }}</td>
                  <td>{{ row.gatewayOrderId || '--' }}</td>
                  <td>{{ row.gatewayPaymentId || '--' }}</td>
                  <td>{{ row.bookingNumber || '--' }}</td>
                  <td><span class="signature" [class.signature-ok]="row.isSignatureVerified" [class.signature-failed]="!row.isSignatureVerified">{{ row.isSignatureVerified ? 'Verified' : 'Failed' }}</span></td>
                  <td><span class="status" [class.status-success]="row.processingStatus === 'Processed' || row.processingStatus === 'Verified'" [class.status-danger]="row.processingStatus === 'Failed'" [class.status-muted]="row.processingStatus === 'Duplicate' || row.processingStatus === 'Ignored'">{{ row.processingStatus }}</span></td>
                  <td>{{ row.errorMessage || '--' }}</td>
                  <td>
                    <section class="row-actions">
                      <button type="button" class="secondary" (click)="view(row)">Payload</button>
                      <button type="button" class="secondary" [disabled]="!canOpenSession(row)" (click)="openSession(row)">Session</button>
                      <button type="button" class="secondary" [disabled]="!row.bookingId" (click)="openBooking(row)">Booking</button>
                    </section>
                  </td>
                </tr>
              }
            </tbody>
          </table>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[10, 25, 50]" (page)="pageChanged($event)" />
        </section>
      }

      @if (selected) {
        <section class="payload-panel">
          <header>
            <section>
              <span>{{ selected.providerName }}</span>
              <strong>{{ selected.eventType }}</strong>
            </section>
            <button type="button" class="secondary" (click)="selected = null">Close</button>
          </header>
          <dl class="payload-meta">
            <div><dt>Event Id</dt><dd>{{ selected.eventId || '--' }}</dd></div>
            <div><dt>Order Id</dt><dd>{{ selected.gatewayOrderId || '--' }}</dd></div>
            <div><dt>Payment Id</dt><dd>{{ selected.gatewayPaymentId || '--' }}</dd></div>
            <div><dt>Processed On</dt><dd>{{ selected.processedOnUtc ? (selected.processedOnUtc | date: 'dd-MMM-yyyy HH:mm') : '--' }}</dd></div>
          </dl>
          <nav class="payload-tabs">
            <button type="button" [class.active]="payloadView === 'payload'" (click)="payloadView = 'payload'">Payload</button>
            <button type="button" [class.active]="payloadView === 'headers'" (click)="payloadView = 'headers'">Headers</button>
          </nav>
          <pre>{{ payloadView === 'payload' ? formatJson(selected.rawPayload) : formatJson(selected.headersJson) }}</pre>
        </section>
      }
    </section>
  `,
  styleUrl: './payment-gateway-events-page.component.scss',
})
export class PaymentGatewayEventsPageComponent implements OnInit {
  private readonly api = inject(PaymentGatewayService);
  private readonly router = inject(Router);
  readonly statuses = ['Received', 'Verified', 'Processed', 'Ignored', 'Failed', 'Duplicate'];
  filters = emptyFilters();
  rows: PaymentGatewayEvent[] = [];
  selected: PaymentGatewayEvent | null = null;
  payloadView: 'payload' | 'headers' = 'payload';
  page = 1;
  pageSize = 10;
  totalCount = 0;
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  search() {
    this.page = 1;
    this.load();
  }

  clearFilters() {
    this.filters = emptyFilters();
    this.search();
  }

  load() {
    this.errorMessage = '';
    this.api.events({ ...this.filters, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
      },
      error: error => this.errorMessage = apiMessage(error, 'Unable to load gateway events.'),
    });
  }

  pageChanged(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  view(row: PaymentGatewayEvent) {
    this.payloadView = 'payload';
    this.api.event(row.paymentGatewayEventId).subscribe({
      next: event => this.selected = event,
      error: error => this.errorMessage = apiMessage(error, 'Unable to load gateway event.'),
    });
  }

  canOpenSession(row: PaymentGatewayEvent) {
    return !!(row.paymentSessionId || row.gatewayOrderId || row.gatewayPaymentId);
  }

  openSession(row: PaymentGatewayEvent) {
    if (!this.canOpenSession(row)) return;
    this.router.navigate(['/admin/billing/online-payment-sessions'], {
      queryParams: {
        gatewayOrderId: row.gatewayOrderId || undefined,
        gatewayPaymentId: row.gatewayPaymentId || undefined,
        bookingNumber: row.bookingNumber || undefined,
      },
    });
  }

  openBooking(row: PaymentGatewayEvent) {
    if (!row.bookingId) return;
    this.router.navigate(['/admin/front-office/bookings', row.bookingId, 'view']);
  }

  formatJson(value?: string | null) {
    if (!value) return '--';
    try {
      return JSON.stringify(JSON.parse(value), null, 2);
    } catch {
      return value;
    }
  }
}

function emptyFilters() {
  return { providerCode: '', eventType: '', processingStatus: '', dateFrom: '', dateTo: '', gatewayOrderId: '', gatewayPaymentId: '', bookingNumber: '' };
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
