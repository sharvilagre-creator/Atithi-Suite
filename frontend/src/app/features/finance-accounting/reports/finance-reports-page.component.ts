import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { Observable } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import { FinanceReportsService } from '../../../core/services/finance-reports.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';
import {
  FINANCE_FILTER_TITLE,
  ShellTopFilterDrawerService,
  financeHotelFilterOptions,
  upsertFinanceShellFilters,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../finance-shell-filter-options';

type ReportCode = 'trial-balance' | 'general-ledger' | 'profit-loss' | 'balance-sheet' | 'cash-book' | 'bank-book' | 'day-book';

@Component({
  selector: 'app-finance-reports-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Finance Reports</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Run</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Report</span><strong>{{ title }}</strong></article>
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Rows</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Period</span><strong>{{ fromDate }} to {{ toDate }}</strong></article>
      </section>

      <header class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Apply</button>
        </section>
      </header>

      <section class="finance-table-wrap">
        <h2>{{ title }}</h2>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rows.length) {
          <p class="finance-empty">No report rows found.</p>
        } @else {
          <table class="finance-table">
            @if (reportCode === 'trial-balance') {
              <thead><tr><th>Account</th><th>Opening Dr</th><th>Opening Cr</th><th>Period Dr</th><th>Period Cr</th><th>Closing Dr</th><th>Closing Cr</th></tr></thead>
              <tbody>
                @for (row of rows; track row['accountId']) {
                  <tr><td>{{ row['accountCode'] }} {{ row['accountName'] }}</td><td>{{ money(row['openingDebit']) }}</td><td>{{ money(row['openingCredit']) }}</td><td>{{ money(row['periodDebit']) }}</td><td>{{ money(row['periodCredit']) }}</td><td>{{ money(row['closingDebit']) }}</td><td>{{ money(row['closingCredit']) }}</td></tr>
                }
              </tbody>
            } @else if (reportCode === 'profit-loss' || reportCode === 'balance-sheet') {
              <thead><tr><th>Class</th><th>Type</th><th>Account</th><th>Debit</th><th>Credit</th><th>Balance</th></tr></thead>
              <tbody>
                @for (row of rows; track row['accountId']) {
                  <tr><td>{{ row['accountClass'] }}</td><td>{{ row['accountType'] }}</td><td>{{ row['accountCode'] }} {{ row['accountName'] }}</td><td>{{ money(row['debitAmount']) }}</td><td>{{ money(row['creditAmount']) }}</td><td>{{ money(row['balanceAmount']) }}</td></tr>
                }
              </tbody>
            } @else {
              <thead><tr><th>Date</th><th>Journal</th><th>Document</th><th>Description</th><th>Debit</th><th>Credit</th><th>Running</th></tr></thead>
              <tbody>
                @for (row of rows; track row['journalNumber'] + '-' + row['postingDate']) {
                  <tr><td>{{ row['postingDate'] }}</td><td>{{ row['journalNumber'] }}</td><td>{{ row['sourceDocumentNumber'] || '--' }}</td><td>{{ row['description'] || '--' }}</td><td>{{ money(row['debitAmount']) }}</td><td>{{ money(row['creditAmount']) }}</td><td>{{ money(row['runningBalance']) }}</td></tr>
                }
              </tbody>
            }
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./finance-reports-page.component.scss'],
})
export class FinanceReportsPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceReportsService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  reportCode: ReportCode = 'trial-balance';
  hotelId = '';
  accountId = '';
  fromDate = firstOfMonth();
  toDate = today();
  rows: Array<Record<string, string | number | null | undefined>> = [];
  errorMessage = '';

  get title() {
    return this.reportCode.split('-').map(word => word[0].toUpperCase() + word.slice(1)).join(' ');
  }

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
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
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'reports');
      return;
    }

    const query = { hotelId: this.hotelId, accountId: this.accountId, fromDate: this.fromDate, toDate: this.toDate, asOfDate: this.toDate };
    const request: Observable<unknown[]> = this.reportCode === 'trial-balance'
      ? this.service.trialBalance(query)
      : this.reportCode === 'general-ledger'
        ? this.service.generalLedger(query)
        : this.reportCode === 'profit-loss'
          ? this.service.profitLoss(query)
          : this.reportCode === 'balance-sheet'
            ? this.service.balanceSheet(query)
            : this.reportCode === 'cash-book'
              ? this.service.cashBook(query)
              : this.reportCode === 'bank-book'
                ? this.service.bankBook(query)
                : this.service.dayBook(query);
    request.subscribe({
      next: (rows: unknown[]) => {
        this.rows = rows as Array<Record<string, string | number | null | undefined>>;
        this.errorMessage = '';
      },
      error: (error: unknown) => this.errorMessage = readError(error),
    });
  }

  money(value: string | number | null | undefined) {
    return Number(value ?? 0).toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.accountId = '';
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
      this.financeReportsShellFilterConfig()
    );
  }

  private financeReportsShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-reports',
      title: FINANCE_FILTER_TITLE,
      fields: [
        {
          id: 'reportCode',
          label: 'Report',
          type: 'select',
          options: [
            { label: 'Trial Balance', value: 'trial-balance' },
            { label: 'General Ledger', value: 'general-ledger' },
            { label: 'Profit And Loss', value: 'profit-loss' },
            { label: 'Balance Sheet', value: 'balance-sheet' },
            { label: 'Cash Book', value: 'cash-book' },
            { label: 'Bank Book', value: 'bank-book' },
            { label: 'Day Book', value: 'day-book' },
          ],
          defaultValue: 'trial-balance',
        },
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: financeHotelFilterOptions(this.hotels),
          disabled: !this.hotels.length,
          width: 'lg',
        },
        {
          id: 'accountId',
          label: 'Account ID',
          type: 'text',
          placeholder: 'Account ID',
          width: 'lg',
        },
        {
          id: 'fromDate',
          label: 'From',
          type: 'date',
          width: 'sm',
          defaultValue: firstOfMonth(),
        },
        {
          id: 'toDate',
          label: 'To / As Of',
          type: 'date',
          width: 'sm',
          defaultValue: today(),
        },
      ],
      values: {
        reportCode: this.reportCode,
        hotelId: this.hotelId,
        accountId: this.accountId,
        fromDate: this.fromDate,
        toDate: this.toDate,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.reportCode = (values['reportCode'] || 'trial-balance') as ReportCode;
    this.hotelId = values['hotelId'] ?? '';
    this.accountId = this.hotelId !== previousHotelId ? '' : (values['accountId'] ?? '');
    this.fromDate = values['fromDate'] ?? '';
    this.toDate = values['toDate'] ?? '';
    this.registerShellFilters();
    this.load();
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function firstOfMonth(): string {
  const now = new Date();
  return new Date(now.getFullYear(), now.getMonth(), 1).toISOString().slice(0, 10);
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
