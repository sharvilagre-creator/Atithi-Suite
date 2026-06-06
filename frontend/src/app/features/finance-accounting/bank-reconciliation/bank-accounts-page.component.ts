import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { BankAccount, ChartOfAccount, SaveBankAccountRequest } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';

@Component({
  selector: 'app-bank-accounts-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>Bank Accounts</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
          <button type="button" class="finance-button secondary" (click)="reset()">New</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Bank Accounts</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Ledger Accounts</span><strong>{{ accounts.length }}</strong></article>
        <article class="finance-kpi"><span>Active</span><strong>{{ activeBankAccounts }}</strong></article>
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
      </header>

      <form class="finance-form" (ngSubmit)="save()">
        <h2>Bank Account</h2>
        <label class="finance-field">
          <span>Ledger Account</span>
          <select [(ngModel)]="form.accountId" name="accountId">
            <option value="">Select</option>
            @for (account of accounts; track account.accountId) {
              <option [value]="account.accountId">{{ account.accountCode }} - {{ account.accountName }}</option>
            }
          </select>
        </label>
        <label class="finance-field">
          <span>Bank Name</span>
          <input [(ngModel)]="form.bankName" name="bankName" />
        </label>
        <label class="finance-field">
          <span>Masked Number</span>
          <input [(ngModel)]="form.accountNumberMasked" name="accountNumberMasked" />
        </label>
        <label class="finance-field">
          <span>IFSC</span>
          <input [(ngModel)]="form.ifscCode" name="ifscCode" />
        </label>
        <label class="finance-field">
          <span>Display Name</span>
          <input [(ngModel)]="form.accountDisplayName" name="accountDisplayName" />
        </label>
        <section class="finance-actions">
          <button type="submit" class="finance-button" [disabled]="!hotelId || !form.accountId">Save</button>
        </section>
      </form>

      <section class="finance-table-wrap">
        <h2>Bank Accounts</h2>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rows.length) {
          <p class="finance-empty">No bank accounts found.</p>
        } @else {
          <table class="finance-table">
            <thead><tr><th>Name</th><th>Bank</th><th>Account</th><th>IFSC</th><th>Status</th><th></th></tr></thead>
            <tbody>
              @for (row of rows; track row.bankAccountId) {
                <tr>
                  <td>{{ row.accountDisplayName }}</td>
                  <td>{{ row.bankName }}</td>
                  <td>{{ row.accountNumberMasked || '--' }}</td>
                  <td>{{ row.ifscCode || '--' }}</td>
                  <td><span class="finance-status" [class.neutral]="row.status !== 'Active'">{{ row.status }}</span></td>
                  <td><button type="button" class="finance-button secondary" (click)="edit(row)">Edit</button></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./bank-accounts-page.component.scss'],
})
export class BankAccountsPageComponent implements OnInit {
  private readonly service = inject(FinanceSetupService);
  private readonly auth = inject(AuthService);

  hotels: UserHotel[] = [];
  hotelId = '';
  accounts: ChartOfAccount[] = [];
  rows: BankAccount[] = [];
  errorMessage = '';
  form: SaveBankAccountRequest = this.blank();

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? (this.hotelId || 'Select hotel');
  }

  get activeBankAccounts() {
    return this.rows.filter(row => row.status === 'Active').length;
  }

  ngOnInit() {
    this.loadHotelOptions();
    this.load();
  }

  load() {
    if (!this.hotelId) {
      this.accounts = [];
      this.rows = [];
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'bank accounts');
      return;
    }

    this.service.chartOfAccounts({ hotelId: this.hotelId, status: 'Active' }).subscribe({
      next: accounts => {
        this.accounts = accounts;
        if (!this.form.accountId || !accounts.some(account => account.accountId === this.form.accountId)) {
          this.form.accountId = accounts[0]?.accountId ?? '';
        }
      },
      error: error => this.errorMessage = readError(error),
    });
    this.service.bankAccounts(this.hotelId).subscribe({
      next: rows => {
        this.rows = rows;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  save() {
    this.service.saveBankAccount({ ...this.form, hotelId: this.hotelId }).subscribe({
      next: () => {
        this.reset();
        this.load();
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  edit(row: BankAccount) {
    this.form = { ...row };
  }

  reset() {
    this.form = this.blank();
    this.form.accountId = this.accounts[0]?.accountId ?? '';
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.accounts = [];
    this.rows = [];
    this.form = this.blank();
    this.load();
  }

  private loadHotelOptions() {
    const user = this.auth.currentUser();
    this.hotels = financeHotelOptions(user);
    this.hotelId = selectFinanceHotelId(user, this.hotelId);
  }

  private blank(): SaveBankAccountRequest {
    return { hotelId: this.hotelId, accountId: '', bankName: '', accountDisplayName: '', accountNumberMasked: '', ifscCode: '', status: 'Active' };
  }
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
