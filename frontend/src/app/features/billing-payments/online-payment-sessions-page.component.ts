import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import type { PaymentSession } from '../../core/models/payment-gateway.model';
import { PaymentGatewayService } from '../../core/services/payment-gateway.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScrollColumnsComponent } from '../../shared/components/pms-scroll-columns/pms-scroll-columns.component';
import { AmenityEmptyStateComponent } from '../amenities-master/shared/amenity-empty-state.component';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-online-payment-sessions-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityEmptyStateComponent, AmenityPagerComponent, PmsScrollColumnsComponent],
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
          <app-pms-scroll-columns title="Online Payment Sessions" />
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
          <app-amenity-pager [length]="totalCount" [pageIndex]="page - 1" [pageSize]="pageSize" [pageSizeOptions]="[10, 25, 50]" [showScrollActions]="false" (page)="pageChanged($event)" />
        </section>
      }
    </section>
  `,
  styleUrl: './online-payment-sessions-page.component.scss',
})
export class OnlinePaymentSessionsPageComponent implements OnInit, OnDestroy {
  private readonly api = inject(PaymentGatewayService);
  private readonly route = inject(ActivatedRoute, { optional: true });
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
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
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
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

  private registerShellFilters(): void {
    const config = this.paymentSessionShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private paymentSessionShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'billing-payments-online-payment-sessions',
      title: 'Online payment session filters',
      fields: [
        {
          id: 'providerCode',
          label: 'Provider',
          type: 'select',
          options: this.providerOptions(),
        },
        {
          id: 'paymentSessionStatus',
          label: 'Status',
          type: 'select',
          options: this.statusOptions(),
        },
        {
          id: 'gatewayOrderId',
          label: 'Gateway Order Id',
          type: 'text',
          placeholder: 'order_xxxxx',
          width: 'lg',
        },
        {
          id: 'gatewayPaymentId',
          label: 'Gateway Payment Id',
          type: 'text',
          placeholder: 'pay_xxxxx',
          width: 'lg',
        },
        {
          id: 'customerMobile',
          label: 'Customer Mobile',
          type: 'text',
          placeholder: '+919876543210',
          width: 'lg',
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      providerCode: this.filters.providerCode,
      paymentSessionStatus: this.filters.paymentSessionStatus,
      gatewayOrderId: this.filters.gatewayOrderId,
      gatewayPaymentId: this.filters.gatewayPaymentId,
      customerMobile: this.filters.customerMobile,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.filters.providerCode = values['providerCode'] || '';
    this.filters.paymentSessionStatus = values['paymentSessionStatus'] || '';
    this.filters.gatewayOrderId = values['gatewayOrderId'] || '';
    this.filters.gatewayPaymentId = values['gatewayPaymentId'] || '';
    this.filters.customerMobile = values['customerMobile'] || '';
    this.page = 1;
    this.registerShellFilters();
    this.load();
  }

  private providerOptions(): ShellTopFilterOption[] {
    return [
      { label: 'All Providers', value: '' },
      { label: 'Razorpay', value: 'RAZORPAY' },
      { label: 'Stripe', value: 'STRIPE' },
      { label: 'Cashfree', value: 'CASHFREE' },
      { label: 'PayU', value: 'PAYU' },
    ];
  }

  private statusOptions(): ShellTopFilterOption[] {
    return [
      { label: 'All Statuses', value: '' },
      ...this.statuses.map(status => ({ label: status, value: status })),
    ];
  }
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
