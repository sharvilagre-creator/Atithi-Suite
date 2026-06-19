import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { PostingQueueItem, SourcePostingRequest } from '../../../core/models/finance.model';
import { FinancePostingService } from '../../../core/services/finance-posting.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';
import {
  FINANCE_FILTER_TITLE,
  ShellTopFilterDrawerService,
  financeHotelFilterOptions,
  financeSelectOptions,
  upsertFinanceShellFilters,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../finance-shell-filter-options';

@Component({
  selector: 'app-posting-queue-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Posting Queue</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Queue Items</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Pending</span><strong>{{ pendingItems }}</strong></article>
        <article class="finance-kpi"><span>Failed</span><strong>{{ failedItems }}</strong></article>
      </section>

      <header class="finance-toolbar finance-toolbar-search">
        <label class="finance-field">
          <span>Event</span>
          <input [(ngModel)]="eventCode" (keyup.enter)="load()" />
        </label>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()" [disabled]="!hotelId">Search</button>
        </section>
      </header>

      <form class="finance-form" (ngSubmit)="queueSource()">
        <h2>Queue Source</h2>
        <label class="finance-field">
          <span>Source Type</span>
          <select [(ngModel)]="source.sourceType" name="sourceType">
            <option value="Invoice">Invoice</option>
            <option value="Payment">Payment</option>
            <option value="Refund">Refund</option>
          </select>
        </label>
        <label class="finance-field">
          <span>Event Code</span>
          <input [(ngModel)]="source.eventCode" name="eventCode" />
        </label>
        <label class="finance-field">
          <span>Document</span>
          <input [(ngModel)]="source.sourceDocumentNumber" name="sourceDocumentNumber" />
        </label>
        <label class="finance-field">
          <span>Posting Date</span>
          <input type="date" [(ngModel)]="source.postingDate" name="postingDate" />
        </label>
        <label class="finance-field">
          <span>Amount</span>
          <input type="number" [(ngModel)]="source.amount" name="amount" />
        </label>
        <label class="finance-field">
          <span>Tax</span>
          <input type="number" [(ngModel)]="source.taxAmount" name="taxAmount" />
        </label>
        <section class="finance-actions">
          <button type="submit" class="finance-button" [disabled]="!hotelId">Queue</button>
        </section>
      </form>

      <section class="finance-table-wrap">
        <h2>Posting Queue</h2>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rows.length) {
          <p class="finance-empty">No queue items found.</p>
        } @else {
          <table class="finance-table">
            <thead><tr><th>Document</th><th>Event</th><th>Source</th><th>Date</th><th>Status</th><th>Attempts</th><th>Error</th><th></th></tr></thead>
            <tbody>
              @for (row of rows; track row.accountingPostingQueueId) {
                <tr>
                  <td>{{ row.sourceDocumentNumber || row.sourceId }}</td>
                  <td>{{ row.eventCode }}</td>
                  <td>{{ row.sourceType }}</td>
                  <td>{{ row.postingDate }}</td>
                  <td><span class="finance-status" [class.bad]="row.queueStatus === 'Failed'" [class.warn]="row.queueStatus === 'Pending'" [class.neutral]="row.queueStatus === 'Processing'">{{ row.queueStatus }}</span></td>
                  <td>{{ row.attemptCount }}</td>
                  <td>{{ row.lastErrorMessage || '--' }}</td>
                  <td><button type="button" class="finance-button secondary" (click)="retry(row)" [disabled]="row.queueStatus === 'Posted'">Retry</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./posting-queue-page.component.scss'],
})
export class PostingQueuePageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinancePostingService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  queueStatus = '';
  eventCode = '';
  rows: PostingQueueItem[] = [];
  errorMessage = '';
  source: SourcePostingRequest = this.blankSource();

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get pendingItems() {
    return this.rows.filter(row => row.queueStatus === 'Pending').length;
  }

  get failedItems() {
    return this.rows.filter(row => row.queueStatus === 'Failed').length;
  }

  ngOnInit() {
    this.loadHotelOptions();
    this.registerShellFilters();
    this.load();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'posting queue items');
      return;
    }

    this.service.queue({ hotelId: this.hotelId, queueStatus: this.queueStatus, eventCode: this.eventCode, pageNumber: 1, pageSize: 50 }).subscribe({
      next: result => {
        this.rows = result.items;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  queueSource() {
    const request = {
      ...this.source,
      hotelId: this.hotelId,
      sourceId: crypto.randomUUID(),
      taxableAmount: Math.max(0, this.source.amount - this.source.taxAmount),
      cashBankAmount: this.source.amount,
    };
    this.service.queueSource(request).subscribe({
      next: () => {
        this.source = this.blankSource();
        this.load();
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  retry(row: PostingQueueItem) {
    this.service.retry(row.accountingPostingQueueId).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = readError(error),
    });
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.source.hotelId = hotelId;
    this.registerShellFilters();
    this.load();
  }

  private loadHotelOptions() {
    const user = this.auth.currentUser();
    this.hotels = financeHotelOptions(user);
    this.hotelId = selectFinanceHotelId(user, this.hotelId);
    this.source.hotelId = this.hotelId;
  }

  private registerShellFilters(): void {
    this.unregisterShellFilters = upsertFinanceShellFilters(
      this.shellFilters,
      this.unregisterShellFilters,
      this.postingQueueShellFilterConfig()
    );
  }

  private postingQueueShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-posting-queue',
      title: FINANCE_FILTER_TITLE,
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: financeHotelFilterOptions(this.hotels),
          disabled: !this.hotels.length,
          width: 'lg',
        },
        {
          id: 'queueStatus',
          label: 'Status',
          type: 'select',
          options: financeSelectOptions('All statuses', ['Pending', 'Processing', 'Posted', 'Failed']),
        },
      ],
      values: {
        hotelId: this.hotelId,
        queueStatus: this.queueStatus,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] ?? '';
    this.queueStatus = values['queueStatus'] ?? '';
    this.source.hotelId = this.hotelId;
    this.registerShellFilters();
    this.load();
  }

  private blankSource(): SourcePostingRequest {
    return {
      hotelId: this.hotelId,
      sourceId: '',
      sourceType: 'Invoice',
      eventCode: 'INVOICE_POSTED',
      sourceDocumentNumber: '',
      postingDate: today(),
      amount: 1000,
      taxableAmount: 900,
      taxAmount: 100,
      cashBankAmount: 1000,
    };
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
