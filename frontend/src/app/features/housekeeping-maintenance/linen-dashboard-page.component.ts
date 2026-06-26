import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { LinenDashboardResponse } from '../../core/models/linen-laundry.model';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { LinenRoutedPageBase, money, quantity, statusClass, todayInput } from './linen-shared';

@Component({
  selector: 'app-linen-dashboard-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, PmsScreenLoaderComponent],
  styleUrls: ['./linen-pages.css'],
  template: `
    <section class="linen-page">
      <header class="linen-heading">
        <section>
          <p>Housekeeping & Maintenance</p>
          <h1>Linen Dashboard</h1>
          <span>{{ selectedHotelName }} | Stock posture, low-stock exceptions, and pending laundry movement</span>
        </section>
        <section class="linen-heading-actions">
          <button type="button" class="linen-button primary" (click)="load()" [disabled]="loading || !hotelId">Refresh</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="linen-alert">{{ errorMessage }}</section>
      }

      @if (loading) {
        <app-pms-screen-loader message="Loading dashboard" subtext="Preparing linen dashboard data."></app-pms-screen-loader>
      }

      <section class="linen-summary">
        @for (card of summaryCards; track card.label) {
          <article>
            <span>{{ card.label }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="linen-workspace">
        <section class="linen-panel">
          <header>
            <h2>Low Stock</h2>
            <a class="linen-button" [routerLink]="['/admin/housekeeping-maintenance/linen-stock-balances']" [queryParams]="{ hotelId: hotelId, lowStockOnly: true }">Open Balances</a>
          </header>
          <section class="linen-table-wrap">
            <table>
              <thead><tr><th>Item</th><th>Location</th><th>Condition</th><th>On Hand</th><th>Minimum</th></tr></thead>
              <tbody>
                @for (row of dashboard?.lowStockItems ?? []; track row.linenStockBalanceId) {
                  <tr>
                    <td><strong>{{ row.itemCode }}</strong> {{ row.itemName }}</td>
                    <td>{{ row.locationName }}</td>
                    <td><span class="linen-badge" [ngClass]="badgeClass(row.conditionStatus)">{{ row.conditionStatus }}</span></td>
                    <td>{{ formatQuantity(row.quantityOnHand) }}</td>
                    <td>{{ formatQuantity(row.minimumStockQty) }}</td>
                  </tr>
                } @empty {
                  <tr><td colspan="5" class="linen-empty">{{ loading ? 'Loading low stock' : 'No low-stock items' }}</td></tr>
                }
              </tbody>
            </table>
          </section>
        </section>

        <section class="linen-panel">
          <header>
            <h2>Pending Laundry</h2>
            <a class="linen-button" [routerLink]="['/admin/housekeeping-maintenance/laundry-outwards']" [queryParams]="{ hotelId: hotelId }">Open Outwards</a>
          </header>
          <section class="linen-table-wrap">
            <table>
              <thead><tr><th>Number</th><th>Status</th><th>Expected</th><th>Charge</th></tr></thead>
              <tbody>
                @for (row of dashboard?.pendingLaundry ?? []; track row.documentId) {
                  <tr>
                    <td><strong>{{ row.documentNumber }}</strong></td>
                    <td><span class="linen-badge" [ngClass]="badgeClass(row.status)">{{ row.status }}</span></td>
                    <td>{{ row.expectedReturnDate || '-' }}</td>
                    <td>{{ formatMoney(row.cleaningChargeAmount) }}</td>
                  </tr>
                } @empty {
                  <tr><td colspan="4" class="linen-empty">{{ loading ? 'Loading pending laundry' : 'No pending laundry' }}</td></tr>
                }
              </tbody>
            </table>
          </section>
        </section>
      </section>
    </section>
  `,
})
export class LinenDashboardPageComponent extends LinenRoutedPageBase {
  businessDate = todayInput();
  dashboard: LinenDashboardResponse | null = null;

  override load() {
    if (!this.hotelId) {
      this.dashboard = null;
      return;
    }
    this.setBusy(this.service.dashboard(this.hotelId, { businessDate: this.businessDate }), dashboard => {
      this.dashboard = dashboard;
    });
  }

  protected override shellFilterScreenId() {
    return 'housekeeping-maintenance-linen-dashboard';
  }

  protected override extraShellFilterFields() {
    return [
      {
        id: 'businessDate',
        label: 'Business Date',
        type: 'date' as const,
        width: 'sm' as const,
      },
    ];
  }

  protected override extraShellFilterValues() {
    return {
      businessDate: this.businessDate,
    };
  }

  protected override applyExtraShellFilters(values: Record<string, string>) {
    this.businessDate = values['businessDate'] || todayInput();
  }

  protected override clearData() {
    this.dashboard = null;
  }

  get summaryCards() {
    const summary = this.dashboard?.summary;
    return [
      { label: 'Clean', value: this.formatQuantity(summary?.cleanStock) },
      { label: 'Dirty', value: this.formatQuantity(summary?.dirtyStock) },
      { label: 'In Laundry', value: this.formatQuantity(summary?.inLaundryStock) },
      { label: 'Damaged', value: this.formatQuantity(summary?.damagedStock) },
      { label: 'Lost', value: this.formatQuantity(summary?.lostStock) },
      { label: 'Pending Outwards', value: String(summary?.pendingOutwards ?? 0) },
      { label: 'Pending Inwards', value: String(summary?.pendingInwards ?? 0) },
      { label: 'Replacement Value', value: this.formatMoney(summary?.replacementValue) },
    ];
  }

  formatQuantity(value: number | null | undefined) {
    return quantity(value);
  }

  formatMoney(value: number | null | undefined) {
    return money(value);
  }

  badgeClass(status: string | null | undefined) {
    return statusClass(status);
  }
}
