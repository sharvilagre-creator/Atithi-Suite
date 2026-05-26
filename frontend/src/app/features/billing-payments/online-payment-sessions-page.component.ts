import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import type { PaymentSession } from '../../core/models/payment-gateway.model';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-online-payment-sessions-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent],
  template: `
    <section class="gateway-page">
      <header class="gateway-page-header">
        <section>
          <span>Billing & Payments</span>
          <h1>Online Payment Sessions</h1>
        </section>
        <strong>{{ totalCount }} sessions</strong>
      </header>

      <header class="gateway-toolbar">
        <label><span>Booking Number</span><input [(ngModel)]="filters.bookingNumber" placeholder="BK-2026-000101" (keyup.enter)="search()" /></label>
        <label><span>Provider</span><select [(ngModel)]="filters.providerCode">
          <option value="">All Providers</option>
          <option value="RAZORPAY">Razorpay</option>
          <option value="STRIPE">Stripe</option>
          <option value="CASHFREE">Cashfree</option>
          <option value="PAYU">PayU</option>
        </select></label>
        <label><span>Status</span><select [(ngModel)]="filters.paymentSessionStatus">
          <option value="">All Statuses</option>
          @for (status of statuses; track status) {
            <option [value]="status">{{ status }}</option>
          }
        </select></label>
        <label><span>Gateway Order Id</span><input [(ngModel)]="filters.gatewayOrderId" placeholder="order_xxxxx" (keyup.enter)="search()" /></label>
        <label><span>Gateway Payment Id</span><input [(ngModel)]="filters.gatewayPaymentId" placeholder="pay_xxxxx" (keyup.enter)="search()" /></label>
        <label><span>Customer Mobile</span><input [(ngModel)]="filters.customerMobile" placeholder="+919876543210" (keyup.enter)="search()" /></label>
        <button type="button" class="primary" (click)="search()">Search</button>
      </header>

      @if (message) {
        <p class="gateway-message">{{ message }}</p>
      }

      @if (errorMessage) {
        <app-amenity-empty-state title="Unable to load payment sessions" [message]="errorMessage" />
      } @else if (!rows.length) {
        <app-amenity-empty-state title="No payment sessions found" message="Adjust the filters to review online payment attempts." />
      } @else {
        <section class="app-list-table-wrap gateway-table-wrap">
          <table class="app-list-table gateway-grid">
            <thead>
              <tr>
                <th>Session Number</th>
                <th>Booking Number</th>
                <th>Provider</th>
                <th>Amount</th>
                <th>Status</th>
                <th>Gateway Order Id</th>
                <th>Gateway Payment Id</th>
                <th>Customer</th>
                <th>Initiated On</th>
                <th>Expires On</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (row of rows; track row.paymentSessionId) {
                <tr>
                  <td>{{ row.sessionNumber }}</td>
                  <td>{{ row.bookingNumber }}</td>
                  <td>{{ row.providerName }}</td>
                  <td>{{ money(row.amount, row.currencyCode) }}</td>
                  <td><span class="status">{{ row.paymentSessionStatus }}</span></td>
                  <td>{{ row.gatewayOrderId || '--' }}</td>
                  <td>{{ row.gatewayPaymentId || '--' }}</td>
                  <td>{{ row.customerName || row.customerMobile || '--' }}</td>
                  <td>{{ row.initiatedOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td>
                  <td>{{ row.expiresOnUtc | date: 'dd-MMM-yyyy HH:mm' }}</td>
                  <td><button type="button" (click)="reconcile(row)">Reconcile</button></td>
                </tr>
              }
            </tbody>
          </table>
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[10, 25, 50]" (page)="pageChanged($event)" />
        </section>
      }
    </section>
  `,
  styleUrl: './online-payment-sessions-page.component.scss',
})
export class OnlinePaymentSessionsPageComponent implements OnInit {
  private readonly api = inject(PaymentGatewayService);
  private readonly route = inject(ActivatedRoute, { optional: true });
  readonly statuses = ['Created', 'Initiated', 'Authorized', 'Paid', 'Failed', 'Cancelled', 'Expired', 'Refunded'];
  filters = { bookingNumber: '', providerCode: '', paymentSessionStatus: '', gatewayOrderId: '', gatewayPaymentId: '', customerMobile: '' };
  rows: PaymentSession[] = [];
  page = 1;
  pageSize = 10;
  totalCount = 0;
  errorMessage = '';
  message = '';

  ngOnInit() {
    this.applyQueryFilters();
    this.load();
  }

  search() {
    this.page = 1;
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.sessions({ ...this.filters, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.rows = result.items;
        this.totalCount = result.totalCount;
      },
      error: error => this.errorMessage = apiMessage(error, 'Unable to load payment sessions.'),
    });
  }

  pageChanged(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }

  reconcile(row: PaymentSession) {
    this.api.reconcile(row.paymentSessionId).subscribe({
      next: result => {
        this.message = result.message;
        this.load();
      },
      error: error => this.errorMessage = apiMessage(error, 'Unable to reconcile payment session.'),
    });
  }

  money(value: number, currency: string) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: currency || 'INR' }).format(value || 0);
  }

  private applyQueryFilters() {
    const params = this.route?.snapshot.queryParamMap;
    if (!params) return;

    this.filters.bookingNumber = params.get('bookingNumber') || this.filters.bookingNumber;
    this.filters.gatewayOrderId = params.get('gatewayOrderId') || this.filters.gatewayOrderId;
    this.filters.gatewayPaymentId = params.get('gatewayPaymentId') || this.filters.gatewayPaymentId;
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
