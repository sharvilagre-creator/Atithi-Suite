import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { ReceivableAgeingBucket, ReceivableEntry } from '../../../core/models/finance.model';
import { FinanceReportsService } from '../../../core/services/finance-reports.service';
import { financeHotelOptions, financeHotelRequiredMessage, selectFinanceHotelId } from '../finance-hotel-options';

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
          <span>Party Type</span>
          <select [(ngModel)]="partyType" (change)="load()">
            <option value="">All</option>
            <option value="Guest">Guest</option>
            <option value="Corporate">Corporate</option>
            <option value="OTA">OTA</option>
            <option value="TravelAgent">Travel Agent</option>
          </select>
        </label>
        <label class="finance-field">
          <span>Status</span>
          <select [(ngModel)]="status" (change)="load()">
            <option value="">All</option>
            <option value="Open">Open</option>
            <option value="PartiallySettled">Partially Settled</option>
            <option value="Settled">Closed</option>
          </select>
        </label>
        <label class="finance-field">
          <span>As Of</span>
          <input type="date" [(ngModel)]="asOfDate" />
        </label>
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
export class ReceivablesPageComponent implements OnInit {
  private readonly service = inject(FinanceReportsService);
  private readonly auth = inject(AuthService);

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
    this.load();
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
    this.load();
  }

  private loadHotelOptions() {
    const user = this.auth.currentUser();
    this.hotels = financeHotelOptions(user);
    this.hotelId = selectFinanceHotelId(user, this.hotelId);
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function readError(error: unknown): string {
  const typed = error as { error?: { message?: string }; message?: string };
  return typed.error?.message ?? typed.message ?? 'Unable to complete finance request.';
}
