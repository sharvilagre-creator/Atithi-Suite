import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { BankReconciliationImportRequest, BankReconciliationLine, CashBankLedgerEntry } from '../../../core/models/finance.model';
import { FinanceReconciliationService } from '../../../core/services/finance-reconciliation.service';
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
  selector: 'app-bank-reconciliation-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Bank Reconciliation</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
          <button type="button" class="finance-button secondary" (click)="loadCandidates()" [disabled]="!hotelId || !bankAccountId">Candidates</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Statement Lines</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Unmatched</span><strong>{{ unmatchedLines }}</strong></article>
        <article class="finance-kpi"><span>Candidates</span><strong>{{ candidates.length }}</strong></article>
      </section>

      <header class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <form class="finance-form" (ngSubmit)="importLine()">
        <h2>Import Statement Line</h2>
        <label class="finance-field">
          <span>Date</span>
          <input type="date" [(ngModel)]="statementDate" name="statementDate" />
        </label>
        <label class="finance-field">
          <span>Reference</span>
          <input [(ngModel)]="bankReferenceNumber" name="bankReferenceNumber" />
        </label>
        <label class="finance-field">
          <span>Description</span>
          <input [(ngModel)]="description" name="description" />
        </label>
        <label class="finance-field">
          <span>Debit</span>
          <input type="number" [(ngModel)]="debitAmount" name="debitAmount" />
        </label>
        <label class="finance-field">
          <span>Credit</span>
          <input type="number" [(ngModel)]="creditAmount" name="creditAmount" />
        </label>
        <section class="finance-actions">
          <button type="submit" class="finance-button" [disabled]="!hotelId || !bankAccountId">Import</button>
        </section>
      </form>

      <form class="finance-form" (ngSubmit)="matchLine()">
        <h2>Manual Match</h2>
        <label class="finance-field">
          <span>Line ID</span>
          <input [(ngModel)]="selectedLineId" name="selectedLineId" />
        </label>
        <label class="finance-field">
          <span>Cash/Bank Entry ID</span>
          <input [(ngModel)]="cashBankLedgerEntryId" name="cashBankLedgerEntryId" />
        </label>
        <label class="finance-field">
          <span>Reason</span>
          <input [(ngModel)]="reason" name="reason" />
        </label>
        <section class="finance-actions">
          <button type="submit" class="finance-button" [disabled]="!selectedLineId || !cashBankLedgerEntryId">Match</button>
          <button type="button" class="finance-button secondary" (click)="ignoreLine()" [disabled]="!selectedLineId">Ignore</button>
          <button type="button" class="finance-button secondary" (click)="loadCandidates()" [disabled]="!hotelId || !bankAccountId">Candidates</button>
        </section>
      </form>

      <section class="finance-split">
        <section class="finance-table-wrap">
          <h2>Statement Lines</h2>
          @if (errorMessage) {
            <p class="finance-error">{{ errorMessage }}</p>
          } @else if (!rows.length) {
            <p class="finance-empty">No statement lines found.</p>
          } @else {
            <table class="finance-table">
              <thead><tr><th>Date</th><th>Reference</th><th>Description</th><th>Debit</th><th>Credit</th><th>Status</th><th></th></tr></thead>
              <tbody>
                @for (row of rows; track row.bankReconciliationLineId) {
                  <tr>
                    <td>{{ row.statementDate }}</td>
                    <td>{{ row.bankReferenceNumber || '--' }}</td>
                    <td>{{ row.description || '--' }}</td>
                    <td>{{ money(row.debitAmount) }}</td>
                    <td>{{ money(row.creditAmount) }}</td>
                    <td><span class="finance-status" [class.warn]="row.matchStatus === 'Unmatched'" [class.neutral]="row.matchStatus === 'Ignored'">{{ row.matchStatus }}</span></td>
                    <td><button type="button" class="finance-button secondary" (click)="select(row)">Select</button></td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </section>

        <section class="finance-table-wrap">
          <h2>Candidates</h2>
          @if (!candidates.length) {
            <p class="finance-empty">No candidates loaded.</p>
          } @else {
            <table class="finance-table">
              <thead><tr><th>Date</th><th>Reference</th><th>Debit</th><th>Credit</th><th></th></tr></thead>
              <tbody>
                @for (candidate of candidates; track candidate.cashBankLedgerEntryId) {
                  <tr>
                    <td>{{ candidate.transactionDate }}</td>
                    <td>{{ candidate.referenceNumber || '--' }}</td>
                    <td>{{ money(candidate.debitAmount) }}</td>
                    <td>{{ money(candidate.creditAmount) }}</td>
                    <td><button type="button" class="finance-button secondary" (click)="cashBankLedgerEntryId = candidate.cashBankLedgerEntryId">Use</button></td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </section>
      </section>
    </section>
  `,
  styleUrls: ['./bank-reconciliation-page.component.scss'],
})
export class BankReconciliationPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceReconciliationService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  bankAccountId = '';
  matchStatus = 'Unmatched';
  rows: BankReconciliationLine[] = [];
  candidates: CashBankLedgerEntry[] = [];
  selectedLineId = '';
  cashBankLedgerEntryId = '';
  statementDate = today();
  bankReferenceNumber = '';
  description = '';
  debitAmount = 0;
  creditAmount = 1000;
  reason = 'Matched to ledger entry';
  errorMessage = '';

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get unmatchedLines() {
    return this.rows.filter(row => row.matchStatus === 'Unmatched').length;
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
      this.candidates = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'bank reconciliation lines');
      return;
    }

    this.service.lines({ hotelId: this.hotelId, bankAccountId: this.bankAccountId, matchStatus: this.matchStatus }).subscribe({
      next: rows => {
        this.rows = rows;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  importLine() {
    const request: BankReconciliationImportRequest = {
      hotelId: this.hotelId,
      bankAccountId: this.bankAccountId,
      lines: [{ statementDate: this.statementDate, bankReferenceNumber: this.bankReferenceNumber, description: this.description, debitAmount: this.debitAmount, creditAmount: this.creditAmount }],
    };
    this.service.importLines(request).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = readError(error),
    });
  }

  matchLine() {
    this.service.match(this.selectedLineId, { cashBankLedgerEntryId: this.cashBankLedgerEntryId, reason: this.reason }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = readError(error),
    });
  }

  ignoreLine() {
    this.service.ignore(this.selectedLineId, { reason: this.reason || 'Ignored during reconciliation' }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = readError(error),
    });
  }

  loadCandidates() {
    if (!this.hotelId) {
      this.candidates = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'reconciliation candidates');
      return;
    }

    const amount = this.debitAmount > 0 ? this.debitAmount : this.creditAmount;
    this.service.candidates({ hotelId: this.hotelId, bankAccountId: this.bankAccountId, amount, statementDate: this.statementDate }).subscribe({
      next: rows => this.candidates = rows,
      error: error => this.errorMessage = readError(error),
    });
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.bankAccountId = '';
    this.rows = [];
    this.candidates = [];
    this.selectedLineId = '';
    this.cashBankLedgerEntryId = '';
    this.registerShellFilters();
    this.load();
  }

  select(row: BankReconciliationLine) {
    this.selectedLineId = row.bankReconciliationLineId;
    this.statementDate = row.statementDate;
    this.bankReferenceNumber = row.bankReferenceNumber ?? '';
    this.debitAmount = row.debitAmount;
    this.creditAmount = row.creditAmount;
  }

  money(value: number) {
    return value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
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
      this.bankReconciliationShellFilterConfig()
    );
  }

  private bankReconciliationShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-bank-reconciliation',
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
          id: 'bankAccountId',
          label: 'Bank Account ID',
          type: 'text',
          placeholder: 'Bank Account ID',
          width: 'lg',
        },
        {
          id: 'matchStatus',
          label: 'Status',
          type: 'select',
          options: financeMappedOptions('All statuses', [
            ['Unmatched', 'Unmatched'],
            ['Matched', 'Matched'],
            ['Manually Matched', 'ManuallyMatched'],
            ['Ignored', 'Ignored'],
          ]),
          defaultValue: 'Unmatched',
        },
      ],
      values: {
        hotelId: this.hotelId,
        bankAccountId: this.bankAccountId,
        matchStatus: this.matchStatus,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] ?? '';
    this.bankAccountId = this.hotelId !== previousHotelId ? '' : (values['bankAccountId'] ?? '');
    this.matchStatus = values['matchStatus'] ?? 'Unmatched';
    if (this.hotelId !== previousHotelId) {
      this.rows = [];
      this.candidates = [];
      this.selectedLineId = '';
      this.cashBankLedgerEntryId = '';
    }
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
