import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { CashBankLedgerEntry } from '../../../core/models/finance.model';
import { FinanceReportsService } from '../../../core/services/finance-reports.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';

@Component({
  selector: 'app-cash-bank-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Cash And Bank Ledger</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Entries</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Debit</span><strong>{{ money(totalDebit) }}</strong></article>
        <article class="finance-kpi"><span>Credit</span><strong>{{ money(totalCredit) }}</strong></article>
      </section>

      <header class="finance-toolbar">
        <label class="finance-field">
          <span>Hotel</span>
          <select [(ngModel)]="hotelId" (ngModelChange)="changeHotel($event)" [disabled]="!hotels.length">
            <option value="">Select hotel</option>
            @for (hotel of hotels; track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label class="finance-field">
          <span>Bank Account ID</span>
          <input [(ngModel)]="bankAccountId" (keyup.enter)="load()" />
        </label>
        <label class="finance-field">
          <span>Status</span>
          <select [(ngModel)]="reconciliationStatus" (change)="load()">
            <option value="">All</option>
            <option value="Unreconciled">Unreconciled</option>
            <option value="Matched">Matched</option>
            <option value="Ignored">Ignored</option>
          </select>
        </label>
      </header>

      <section class="finance-table-wrap">
        <h2>Cash And Bank Ledger</h2>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rows.length) {
          <p class="finance-empty">No cash or bank entries found.</p>
        } @else {
          <table class="finance-table">
            <thead><tr><th>Date</th><th>Reference</th><th>Method</th><th>Description</th><th>Debit</th><th>Credit</th><th>Status</th></tr></thead>
            <tbody>
              @for (row of rows; track row.cashBankLedgerEntryId) {
                <tr>
                  <td>{{ row.transactionDate }}</td>
                  <td>{{ row.referenceNumber || '--' }}</td>
                  <td>{{ row.paymentMethod || '--' }}</td>
                  <td>{{ row.description || '--' }}</td>
                  <td>{{ money(row.debitAmount) }}</td>
                  <td>{{ money(row.creditAmount) }}</td>
                  <td><span class="finance-status" [class.warn]="row.reconciliationStatus === 'Unreconciled'">{{ row.reconciliationStatus }}</span></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./cash-bank-page.component.scss'],
})
export class CashBankPageComponent implements OnInit {
  private readonly service = inject(FinanceReportsService);
  private readonly auth = inject(AuthService);

  hotels: UserHotel[] = [];
  hotelId = '';
  bankAccountId = '';
  reconciliationStatus = '';
  rows: CashBankLedgerEntry[] = [];
  errorMessage = '';

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get totalDebit() {
    return this.rows.reduce((sum, row) => sum + row.debitAmount, 0);
  }

  get totalCredit() {
    return this.rows.reduce((sum, row) => sum + row.creditAmount, 0);
  }

  ngOnInit() {
    this.loadHotelOptions();
    this.load();
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'cash and bank ledger');
      return;
    }

    this.service.cashBankLedger({ hotelId: this.hotelId, bankAccountId: this.bankAccountId, reconciliationStatus: this.reconciliationStatus }).subscribe({
      next: rows => {
        this.rows = rows;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  money(value: number) {
    return value.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.bankAccountId = '';
    this.load();
  }

  private loadHotelOptions() {
    const user = this.auth.currentUser();
    this.hotels = financeHotelOptions(user);
    this.hotelId = selectFinanceHotelId(user, this.hotelId);
  }
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
