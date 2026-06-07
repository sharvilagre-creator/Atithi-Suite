import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { LinenReportRow } from '../../core/models/linen-laundry.model';
import { LinenRoutedPageBase, money, quantity, todayInput } from './linen-shared';

const REPORT_TYPES = [
  { value: 'stock-summary', label: 'Stock Summary' },
  { value: 'laundry-pending', label: 'Pending Laundry' },
  { value: 'damage-loss', label: 'Damage & Loss' },
  { value: 'laundry-cost', label: 'Laundry Cost' },
] as const;

@Component({
  selector: 'app-linen-reports-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  styleUrls: ['./linen-pages.css'],
  template: `
    <section class="linen-page">
      <header class="linen-heading">
        <section>
          <p>Housekeeping & Maintenance</p>
          <h1>Linen Reports</h1>
          <span>Operational stock, laundry, cost, and damage/loss summaries</span>
        </section>
        <section class="linen-heading-actions">
          <label>
            <span>Hotel</span>
            <select [ngModel]="hotelId" (ngModelChange)="changeHotel($event)" [disabled]="!hotels.length">
              <option value="">Select hotel</option>
              @for (hotel of hotels; track hotel.hotelId) {
                <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
              }
            </select>
          </label>
          <button type="button" class="linen-button primary" (click)="load()" [disabled]="loading || !hotelId">Run</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="linen-alert">{{ errorMessage }}</section>
      }

      <section class="linen-toolbar">
        <label><span>Report</span><select [(ngModel)]="reportType">@for (report of reportTypes; track report.value) { <option [value]="report.value">{{ report.label }}</option> }</select></label>
        <label><span>From</span><input type="date" [(ngModel)]="fromDate" /></label>
        <label><span>To</span><input type="date" [(ngModel)]="toDate" /></label>
        <label><span>Item ID</span><input [(ngModel)]="linenItemId" /></label>
        <label><span>Location ID</span><input [(ngModel)]="linenLocationId" /></label>
      </section>

      <section class="linen-summary">
        <article><span>Rows</span><strong>{{ rows.length }}</strong></article>
        <article><span>Quantity</span><strong>{{ formatQuantity(totalQuantity) }}</strong></article>
        <article><span>Amount</span><strong>{{ formatMoney(totalAmount) }}</strong></article>
        <article><span>Documents</span><strong>{{ totalDocuments }}</strong></article>
      </section>

      <section class="linen-panel">
        <header><h2>{{ selectedReportLabel }}</h2></header>
        <section class="linen-table-wrap">
          <table>
            <thead><tr><th>Group</th><th>Quantity</th><th>Amount</th><th>Documents</th></tr></thead>
            <tbody>
              @for (row of rows; track row.groupKey) {
                <tr>
                  <td><strong>{{ row.groupName }}</strong><br /><span>{{ row.groupKey }}</span></td>
                  <td>{{ formatQuantity(row.quantity) }}</td>
                  <td>{{ formatMoney(row.amount) }}</td>
                  <td>{{ row.documentCount }}</td>
                </tr>
              } @empty {
                <tr><td colspan="4" class="linen-empty">{{ loading ? 'Loading report' : 'No report rows' }}</td></tr>
              }
            </tbody>
          </table>
        </section>
      </section>
    </section>
  `,
})
export class LinenReportsPageComponent extends LinenRoutedPageBase {
  reportTypes = REPORT_TYPES;
  reportType = 'stock-summary';
  fromDate = todayInput();
  toDate = todayInput();
  linenItemId = '';
  linenLocationId = '';
  rows: LinenReportRow[] = [];

  override load() {
    if (!this.hotelId) return;
    this.setBusy(this.service.report(this.hotelId, this.reportType, {
      fromDate: this.fromDate,
      toDate: this.toDate,
      linenItemId: this.linenItemId,
      linenLocationId: this.linenLocationId,
      pageSize: 200,
    }), page => {
      this.rows = page.items;
    });
  }

  get selectedReportLabel() {
    return this.reportTypes.find(report => report.value === this.reportType)?.label ?? 'Linen Report';
  }

  get totalQuantity() {
    return this.rows.reduce((total, row) => total + row.quantity, 0);
  }

  get totalAmount() {
    return this.rows.reduce((total, row) => total + row.amount, 0);
  }

  get totalDocuments() {
    return this.rows.reduce((total, row) => total + row.documentCount, 0);
  }

  formatQuantity(value: number | null | undefined) {
    return quantity(value);
  }

  formatMoney(value: number | null | undefined) {
    return money(value);
  }
}
