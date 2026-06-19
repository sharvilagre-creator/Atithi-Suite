import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import type { UserHotel } from '../../../core/models/auth.model';
import type { TaxLedgerEntry } from '../../../core/models/finance.model';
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

@Component({
  selector: 'app-gst-output-register-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="finance-page">
      <header class="finance-page-heading">
        <h1>GST Output Register</h1>
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Refresh</button>
        </section>
      </header>

      <header class="finance-toolbar finance-toolbar-actions-only">
        <section class="finance-actions">
          <button type="button" class="finance-button" (click)="load()">Apply</button>
        </section>
      </header>

      <section class="finance-kpis">
        <article class="finance-kpi"><span>Hotel</span><strong>{{ selectedHotelName }}</strong></article>
        <article class="finance-kpi"><span>Entries</span><strong>{{ rows.length }}</strong></article>
        <article class="finance-kpi"><span>Taxable</span><strong>{{ money(total('taxableAmount')) }}</strong></article>
        <article class="finance-kpi"><span>CGST</span><strong>{{ money(total('cgstAmount')) }}</strong></article>
        <article class="finance-kpi"><span>SGST</span><strong>{{ money(total('sgstAmount')) }}</strong></article>
        <article class="finance-kpi"><span>IGST</span><strong>{{ money(total('igstAmount')) }}</strong></article>
      </section>

      <section class="finance-table-wrap">
        <h2>GST Output Register</h2>
        @if (errorMessage) {
          <p class="finance-error">{{ errorMessage }}</p>
        } @else if (!rows.length) {
          <p class="finance-empty">No GST entries found.</p>
        } @else {
          <table class="finance-table">
            <thead><tr><th>Tax</th><th>GSTIN</th><th>Supply</th><th>Taxable</th><th>Rate</th><th>CGST</th><th>SGST</th><th>IGST</th><th>Total</th><th>E-Invoice</th></tr></thead>
            <tbody>
              @for (row of rows; track row.taxLedgerEntryId) {
                <tr>
                  <td>{{ row.taxName || row.taxType }}</td>
                  <td>{{ row.gstinSnapshot || '--' }}</td>
                  <td>{{ row.placeOfSupply || '--' }}</td>
                  <td>{{ money(row.taxableAmount) }}</td>
                  <td>{{ row.taxRate }}</td>
                  <td>{{ money(row.cgstAmount) }}</td>
                  <td>{{ money(row.sgstAmount) }}</td>
                  <td>{{ money(row.igstAmount) }}</td>
                  <td>{{ money(row.totalTaxAmount) }}</td>
                  <td><span class="finance-status" [class.warn]="!row.irn">{{ row.eInvoiceStatus || 'Pending' }}</span></td>
                </tr>
              }
            </tbody>
          </table>
        }
      </section>
    </section>
  `,
  styleUrls: ['./gst-output-register-page.component.scss'],
})
export class GstOutputRegisterPageComponent implements OnInit, OnDestroy {
  private readonly service = inject(FinanceReportsService);
  private readonly auth = inject(AuthService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;

  hotels: UserHotel[] = [];
  hotelId = '';
  fromDate = firstOfMonth();
  toDate = today();
  rows: TaxLedgerEntry[] = [];
  errorMessage = '';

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
      this.errorMessage = financeHotelRequiredMessage(this.hotels, 'GST output register');
      return;
    }

    this.service.gstOutputRegister({ hotelId: this.hotelId, fromDate: this.fromDate, toDate: this.toDate }).subscribe({
      next: rows => {
        this.rows = rows;
        this.errorMessage = '';
      },
      error: error => this.errorMessage = readError(error),
    });
  }

  total(field: keyof Pick<TaxLedgerEntry, 'taxableAmount' | 'cgstAmount' | 'sgstAmount' | 'igstAmount'>) {
    return this.rows.reduce((sum, row) => sum + row[field], 0);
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
      this.gstOutputShellFilterConfig()
    );
  }

  private gstOutputShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'finance-accounting-gst-output-register',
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
    this.hotelId = values['hotelId'] ?? '';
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
