import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { ChartOfAccount, JournalEntry, ManualJournalRequest } from '../../../core/models/finance.model';
import { FinancePostingService } from '../../../core/services/finance-posting.service';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';
import {
  FINANCE_FILTER_TITLE,
  ShellTopFilterDrawerService,
  financeHotelFilterOptions,
  upsertFinanceShellFilters,
  type ShellTopFilterConfig,
  type ShellTopFilterValues,
} from '../finance-shell-filter-options';

@Component({
  selector: 'app-journals-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Journals</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Journals</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Total Debit</span><strong>{{ money(totalDebit) }}</strong></article>
        <article class="finance-kpi"><span>Total Credit</span><strong>{{ money(totalCredit) }}</strong></article>
      </section>

      <header class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Apply</button>
        </section>
      </header>

      <form class="finance-form" (ngSubmit)="createManual()">
        <h2>Manual Journal</h2>
        <label class="finance-field">
          <span>Posting Date</span>
          <input type="date" [(ngModel)]="manual.postingDate" name="postingDate" />
        </label>
        <label class="finance-field">
          <span>Description</span>
          <input [(ngModel)]="manual.description" name="description" />
        </label>
        <label class="finance-field">
          <span>Debit Account</span>
          <select [(ngModel)]="debitAccountId" name="debitAccountId">
            <option value="">Select</option>
            @for (account of accounts; track account.accountId) {
              <option [value]="account.accountId">{{ account.accountCode }} - {{ account.accountName }}</option>
            }
          </select>
        </label>
        <label class="finance-field">
          <span>Credit Account</span>
          <select [(ngModel)]="creditAccountId" name="creditAccountId">
            <option value="">Select</option>
            @for (account of accounts; track account.accountId) {
              <option [value]="account.accountId">{{ account.accountCode }} - {{ account.accountName }}</option>
            }
          </select>
        </label>
        <label class="finance-field">
          <span>Amount</span>
          <input type="number" [(ngModel)]="manualAmount" name="manualAmount" />
        </label>
        <section class="finance-actions">
          <button type="submit" class="finance-button" [disabled]="!hotelId || !debitAccountId || !creditAccountId">Post</button>
        </section>
      </form>

      <section class="finance-split">
        <section class="finance-table-wrap">
          <h2>Journals</h2>
          @if (errorMessage) {
            <p class="finance-error">{{ errorMessage }}</p>
          } @else if (!rows.length) {
            <p class="finance-empty">No journals found.</p>
          } @else {
            <table class="finance-table">
              <thead><tr><th>Number</th><th>Date</th><th>Type</th><th>Debit</th><th>Credit</th><th>Status</th><th></th></tr></thead>
              <tbody>
                @for (row of rows; track row.journalEntryId) {
                  <tr>
                    <td>{{ row.journalNumber }}</td>
                    <td>{{ row.postingDate }}</td>
                    <td>{{ row.journalType }}</td>
                    <td>{{ money(row.totalDebit) }}</td>
                    <td>{{ money(row.totalCredit) }}</td>
                    <td><span class="finance-status">{{ row.journalStatus }}</span></td>
                    <td><button type="button" class="finance-button secondary" (click)="open(row)">Open</button></td>
                  </tr>
                }
              </tbody>
            </table>
          }
        </section>

        <section class="finance-card-list">
          <h2>Journal Detail</h2>
          @if (!selected) {
            <p class="finance-empty">Select a journal.</p>
          } @else {
            <article class="finance-list-item">
              <strong>{{ selected.journalNumber }}</strong>
              <p>{{ selected.description || '--' }}</p>
              <section class="finance-actions">
                <button type="button" class="finance-button warn" (click)="reverse(selected)">Reverse</button>
              </section>
            </article>
            <table class="finance-table">
              <thead><tr><th>Account</th><th>Debit</th><th>Credit</th></tr></thead>
              <tbody>
                @for (line of selected.lines; track line.journalEntryLineId || line.lineNumber) {
                  <tr><td>{{ line.accountCode }} {{ line.accountName }}</td><td>{{ money(line.debitAmount) }}</td><td>{{ money(line.creditAmount) }}</td></tr>
                }
              </tbody>
            </table>
          }
        </section>
      </section>
    </section>
  `,
  styleUrls: ['./journals-page.component.scss'],
})
export class JournalsPageComponent implements OnInit, OnDestroy {
  private readonly posting = inject(FinancePostingService);
  private readonly setup = inject(FinanceSetupService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  fromDate = firstOfMonth();
  toDate = today();
  accounts: ChartOfAccount[] = [];
  rows: JournalEntry[] = [];
  selected: JournalEntry | null = null;
  errorMessage = '';
  debitAccountId = '';
  creditAccountId = '';
  manualAmount = 1000;
  manual: ManualJournalRequest = {
    hotelId: '',
    postingDate: today(),
    journalType: 'Manual',
    description: 'Manual adjustment',
    lines: [],
  };

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get totalDebit() {
    return this.rows.reduce((sum, row) => sum + row.totalDebit, 0);
  }

  get totalCredit() {
    return this.rows.reduce((sum, row) => sum + row.totalCredit, 0);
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
      this.accounts = [];
      this.rows = [];
      this.selected = null;
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'journals');
      return;
    }

    this.setup.chartOfAccounts({ hotelId: this.hotelId, status: 'Active' }).subscribe({
      next: accounts => {
        this.accounts = accounts;
        if (!this.debitAccountId || !accounts.some(account => account.accountId === this.debitAccountId)) {
          this.debitAccountId = accounts[0]?.accountId ?? '';
        }
        if (!this.creditAccountId || !accounts.some(account => account.accountId === this.creditAccountId)) {
          this.creditAccountId = accounts[1]?.accountId ?? accounts[0]?.accountId ?? '';
        }
      },
      error: error => this.errorMessage = readError(error),
    });
    this.posting.journals({ hotelId: this.hotelId, fromDate: this.fromDate, toDate: this.toDate, pageNumber: 1, pageSize: 50 }).subscribe({
      next: result => {
        this.rows = result.items;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  open(row: JournalEntry) {
    this.posting.journal(row.journalEntryId).subscribe({
      next: journal => this.selected = journal,
      error: error => this.errorMessage = readError(error),
    });
  }

  createManual() {
    const request: ManualJournalRequest = {
      ...this.manual,
      hotelId: this.hotelId,
      lines: [
        { accountId: this.debitAccountId, debitAmount: this.manualAmount, creditAmount: 0, description: this.manual.description },
        { accountId: this.creditAccountId, debitAmount: 0, creditAmount: this.manualAmount, description: this.manual.description },
      ],
    };
    this.posting.createManualJournal(request).subscribe({
      next: journal => {
        this.selected = journal;
        this.load();
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  reverse(row: JournalEntry) {
    this.posting.reverseJournal(row.journalEntryId, { reason: 'Manual reversal' }).subscribe({
      next: journal => {
        this.selected = journal;
        this.load();
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  money(value: number) {
    return value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.debitAccountId = '';
    this.creditAccountId = '';
    this.selected = null;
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
      this.journalsShellFilterConfig()
    );
  }

  private journalsShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-journals',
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
          id: 'fromDate',
          label: 'From',
          type: 'date',
          width: 'sm',
          defaultValue: firstOfMonth(),
        },
        {
          id: 'toDate',
          label: 'To',
          type: 'date',
          width: 'sm',
          defaultValue: today(),
        },
      ],
      values: {
        hotelId: this.hotelId,
        fromDate: this.fromDate,
        toDate: this.toDate,
      },
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] ?? '';
    this.fromDate = values['fromDate'] ?? '';
    this.toDate = values['toDate'] ?? '';
    if (this.hotelId !== previousHotelId) {
      this.debitAccountId = '';
      this.creditAccountId = '';
      this.selected = null;
    }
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
