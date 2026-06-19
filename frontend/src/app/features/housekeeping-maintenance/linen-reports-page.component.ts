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
          <button type="button" class="linen-button primary" (click)="load()" [disabled]="loading || !hotelId">Run</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="linen-alert">{{ errorMessage }}</section>
      }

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
    if (!this.hotelId) {
      this.rows = [];
      return;
    }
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

  protected override extraShellFilterFields() {
    return [
      {
        id: 'reportType',
        label: 'Report',
        type: 'select' as const,
        options: this.reportTypes.map(report => ({ label: report.label, value: report.value })),
      },
      {
        id: 'fromDate',
        label: 'From',
        type: 'date' as const,
        width: 'sm' as const,
      },
      {
        id: 'toDate',
        label: 'To',
        type: 'date' as const,
        width: 'sm' as const,
      },
      {
        id: 'linenItemId',
        label: 'Item ID',
        type: 'text' as const,
        width: 'lg' as const,
      },
      {
        id: 'linenLocationId',
        label: 'Location ID',
        type: 'text' as const,
        width: 'lg' as const,
      },
    ];
  }

  protected override extraShellFilterValues() {
    return {
      reportType: this.reportType,
      fromDate: this.fromDate,
      toDate: this.toDate,
      linenItemId: this.linenItemId,
      linenLocationId: this.linenLocationId,
    };
  }

  protected override applyExtraShellFilters(values: Record<string, string>) {
    this.reportType = values['reportType'] || 'stock-summary';
    this.fromDate = values['fromDate'] || todayInput();
    this.toDate = values['toDate'] || todayInput();
    this.linenItemId = values['linenItemId'] || '';
    this.linenLocationId = values['linenLocationId'] || '';
  }

  protected override clearData() {
    this.rows = [];
  }
}
