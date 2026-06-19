import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { ReceivableAgeingBucket, ReceivableEntry } from '../../../core/models/finance.model';
import { FinanceReportsService } from '../../../core/services/finance-reports.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';
import {
  FINANCE_FILTER_TITLE,
  ShellTopFilterDrawerService,
  financeHotelFilterOptions,
  financeMappedOptions,
  upsertFinanceShellFilters,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../finance-shell-filter-options';

@Component({
  selector: 'app-receivables-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Receivables</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
          <button type="button" class="finance-button secondary" (click)="loadAgeing()" [disabled]="!hotelId">Ageing</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Receivables</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Open Items</span><strong>{{ openItems }}</strong></article>
        <article class="finance-kpi"><span>Balance</span><strong>{{ money(totalBalance) }}</strong></article>
      </section>

      <header class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Apply</button>
        </section>
      </header>

      <section class="finance-kpis">
        @for (bucket of ageing; track bucket.bucket) {
          <article class="finance-kpi">
            <span>{{ bucket.bucket }}</span>
            <strong>{{ money(bucket.balanceAmount) }}</strong>
          </article>
        }
      </section>

      <section class="finance-table-wrap">
        <h2>Receivables</h2>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rows.length) {
          <p class="finance-empty">No receivables found.</p>
        } @else {
          <table class="finance-table">
            <thead><tr><th>Document</th><th>Party</th><th>Date</th><th>Due</th><th>Debit</th><th>Credit</th><th>Balance</th><th>Status</th></tr></thead>
            <tbody>
              @for (row of rows; track row.receivableEntryId) {
                <tr>
                  <td>{{ row.documentNumber || '--' }}</td>
                  <td>{{ row.partyType }} {{ row.partyNameSnapshot || '' }}</td>
                  <td>{{ row.documentDate }}</td>
                  <td>{{ row.dueDate || '--' }}</td>
                  <td>{{ money(row.debitAmount) }}</td>
                  <td>{{ money(row.creditAmount) }}</td>
                  <td>{{ money(row.balanceAmount) }}</td>
                  <td><span class="finance-status" [class.neutral]="row.receivableStatus !== 'Open'">{{ row.receivableStatus }}</span></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./receivables-page.component.scss'],
})
export class ReceivablesPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceReportsService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  partyType = '';
  status = 'Open';
  asOfDate = today();
  rows: ReceivableEntry[] = [];
  ageing: ReceivableAgeingBucket[] = [];
  errorMessage = '';

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get openItems() {
    return this.rows.filter(row => row.receivableStatus === 'Open').length;
  }

  get totalBalance() {
    return this.rows.reduce((sum, row) => sum + row.balanceAmount, 0);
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
      this.ageing = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'receivables');
      return;
    }

    this.service.receivables({ hotelId: this.hotelId, partyType: this.partyType, status: this.status }).subscribe({
      next: rows => {
        this.rows = rows;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
    this.loadAgeing();
  }

  loadAgeing() {
    if (!this.hotelId) {
      this.ageing = [];
      return;
    }

    this.service.receivableAgeing({ hotelId: this.hotelId, asOfDate: this.asOfDate }).subscribe({
      next: rows => this.ageing = rows,
      error: error => this.errorMessage = readError(error),
    });
  }

  money(value: number) {
    return value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.registerShellFilters();
    this.load();
  }

  private loadHotelOptions() {
    const user = this.auth.currentUser();
    this.hotels = financeHotelOptions(user);
    this.hotelId = selectFinanceHotelId(user, this.hotelId);
  }

  private registerShellFilters(): void {
    this.unregisterShellFilters = upsertFinanceShellFilters(
      this.shellFilters,
      this.unregisterShellFilters,
      this.receivablesShellFilterConfig()
    );
  }

  private receivablesShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-receivables',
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
          id: 'partyType',
          label: 'Party Type',
          type: 'select',
          options: financeMappedOptions('All parties', [
            ['Guest', 'Guest'],
            ['Corporate', 'Corporate'],
            ['OTA', 'OTA'],
            ['Travel Agent', 'TravelAgent'],
          ]),
        },
        {
          id: 'status',
          label: 'Status',
          type: 'select',
          options: financeMappedOptions('All statuses', [
            ['Open', 'Open'],
            ['Partially Settled', 'PartiallySettled'],
            ['Closed', 'Settled'],
          ]),
          defaultValue: 'Open',
        },
        {
          id: 'asOfDate',
          label: 'As Of',
          type: 'date',
          width: 'sm',
          defaultValue: today(),
        },
      ],
      values: {
        hotelId: this.hotelId,
        partyType: this.partyType,
        status: this.status,
        asOfDate: this.asOfDate,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] ?? '';
    this.partyType = values['partyType'] ?? '';
    this.status = values['status'] ?? 'Open';
    this.asOfDate = values['asOfDate'] ?? '';
    this.registerShellFilters();
    this.load();
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
