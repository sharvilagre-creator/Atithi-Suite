import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { combineLatest, Observable, of, Subscription } from 'rxjs';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type {
  BookingSourceBreakdown,
  DashboardPanelItem,
  DashboardType,
  DemandCalendarWarning,
  FrontDeskDashboardResponse,
  HousekeepingDashboardSummaryResponse,
  MaintenanceDashboardSummaryResponse,
  ManagementDashboardResponse,
  OccupancyTrend,
  PaymentMethodSplit,
  RevenueDashboardResponse,
  RevenueTrend,
  RoomTypePerformance,
} from '../../core/models/reports-dashboard.model';
import { LanguageService } from '../../core/services/language.service';
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../core/services/reports-dashboard.service';
import { TranslationService } from '../../core/services/translation.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';

type DashboardResponse =
  ManagementDashboardResponse |
  FrontDeskDashboardResponse |
  RevenueDashboardResponse |
  HousekeepingDashboardSummaryResponse |
  MaintenanceDashboardSummaryResponse |
  null;

interface KpiCard {
  labelKey: string;
  fallbackLabel: string;
  value: string;
  tone: string;
  reportCode?: string;
}

@Component({
  selector: 'app-reports-dashboard-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe],
  template: `
    <section class="rd-page">
      <header class="rd-heading">
        <section class="rd-title">
          <p>{{ dashboardTypeLabel }}</p>
          <h1>{{ title }}</h1>
          <section class="rd-meta">
            <span>{{ selectedHotelName }}</span>
            <span>{{ dateLabel }}</span>
            <span>{{ t('reports.dashboard.kpiCount', '{count} KPIs', { count: kpiCards.length }) }}</span>
          </section>
        </section>
        <section class="rd-heading-actions">
          <a class="rd-secondary" routerLink="/admin/reports/booking-report">{{ 'reports.common.reports' | t }}</a>
          <button class="rd-secondary" type="button" (click)="exportSummary()" [disabled]="!dashboard">{{ 'reports.actions.exportSummary' | t }}</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="rd-alert">{{ errorMessage }}</section>
      }

      <section class="rd-toolbar" [attr.aria-label]="t('reports.dashboard.filters', 'Dashboard filters')">
        <label>
          <span>{{ 'reports.filters.hotel' | t }}</span>
          <select [(ngModel)]="hotelId" (ngModelChange)="hotelChanged($event)">
            <option value="">{{ 'reports.filters.selectHotel' | t }}</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>

        @if (isRangeDashboard) {
          <label>
            <span>{{ 'reports.filters.fromDate' | t }}</span>
            <input type="date" [(ngModel)]="fromDate" />
          </label>
          <label>
            <span>{{ 'reports.filters.toDate' | t }}</span>
            <input type="date" [(ngModel)]="toDate" />
          </label>
          @if (dashboardType === 'revenue') {
            <label>
              <span>{{ 'reports.filters.groupBy' | t }}</span>
              <select [(ngModel)]="groupBy">
                <option value="day">{{ 'reports.groupBy.day' | t }}</option>
                <option value="week">{{ 'reports.groupBy.week' | t }}</option>
                <option value="month">{{ 'reports.groupBy.month' | t }}</option>
              </select>
            </label>
          }
          <label>
            <span>{{ t('reports.filters.overlayType', 'Demand Overlay') }}</span>
            <select [(ngModel)]="overlayType">
              <option value="">{{ t('reports.filters.allDemandDates', 'All demand dates') }}</option>
              @for (option of overlayTypeOptions; track option.value) {
                <option [value]="option.value">{{ option.label }}</option>
              }
            </select>
          </label>
          <label>
            <span>{{ t('reports.filters.demandLevel', 'Demand Level') }}</span>
            <select [(ngModel)]="demandLevel">
              <option value="">{{ t('reports.filters.allDemandLevels', 'All demand levels') }}</option>
              @for (option of demandLevelOptions; track option.value) {
                <option [value]="option.value">{{ option.label }}</option>
              }
            </select>
          </label>
        } @else {
          <label>
            <span>{{ 'reports.filters.businessDate' | t }}</span>
            <input type="date" [(ngModel)]="businessDate" />
          </label>
        }

        <button class="rd-primary" type="button" (click)="load()" [disabled]="!hotelId || loading">
          {{ loading ? ('common.refreshing' | t) : ('common.refresh' | t) }}
        </button>
      </section>

      <section class="rd-kpis">
        @for (card of kpiCards; track card.labelKey) {
          <a class="rd-kpi" [ngClass]="card.tone" [routerLink]="card.reportCode ? ['/admin/reports', card.reportCode] : null">
            <span>{{ kpiLabel(card) }}</span>
            <strong>{{ card.value }}</strong>
          </a>
        }
      </section>

      @if (demandWarnings.length) {
        <section class="rd-warnings" [attr.aria-label]="t('reports.dashboard.demandWarnings', 'Demand warnings')">
          @for (warning of demandWarnings; track warning.warningType + warning.date + warning.title) {
            <article class="rd-warning" [ngClass]="warning.warningType">
              <section>
                <span>{{ warning.date }}</span>
                <strong>{{ warning.title }}</strong>
              </section>
              <p>{{ warning.message }}</p>
              <footer>
                <span>{{ warning.overlayType || t('reports.filters.overlayType', 'Demand Overlay') }}</span>
                <span>{{ warning.demandLevel }}</span>
                @if (warning.availableRooms !== null && warning.availableRooms !== undefined) {
                  <span>{{ t('reports.dashboard.availableRooms', '{available}/{total} rooms', { available: warning.availableRooms, total: warning.totalRooms || 0 }) }}</span>
                }
              </footer>
            </article>
          }
        </section>
      }

      <section class="rd-grid">
        @if (revenueTrend.length) {
          <article class="rd-panel">
            <header><h2>{{ 'reports.dashboard.revenueTrend' | t }}</h2></header>
            <section class="rd-bars">
              @for (item of revenueTrend; track item.label) {
                <div class="rd-bar-row">
                  <span>{{ item.label }}</span>
                  <div><i [style.width.%]="barWidth(item.totalRevenue, maxRevenue)"></i></div>
                  <strong>{{ money(item.totalRevenue) }}</strong>
                </div>
              }
            </section>
          </article>
        }

        @if (occupancyTrend.length) {
          <article class="rd-panel">
            <header><h2>{{ 'reports.dashboard.occupancyTrend' | t }}</h2></header>
            <section class="rd-bars">
              @for (item of occupancyTrend; track item.label) {
                <div class="rd-bar-row">
                  <span>{{ item.label }}</span>
                  <div><i class="occupancy" [style.width.%]="item.occupancyPercentage"></i></div>
                  <strong>{{ number(item.occupancyPercentage) }}%</strong>
                </div>
              }
            </section>
          </article>
        }

        @if (bookingSourceBreakdown.length) {
          <article class="rd-panel">
            <header><h2>{{ 'reports.dashboard.bookingSources' | t }}</h2></header>
            <section class="rd-list">
              @for (item of bookingSourceBreakdown; track item.bookingSourceName) {
                <div>
                  <span>{{ item.bookingSourceName }}</span>
                  <strong>{{ item.bookingCount }}</strong>
                </div>
              }
            </section>
          </article>
        }

        @if (paymentMethodSplit.length) {
          <article class="rd-panel">
            <header><h2>{{ 'reports.dashboard.paymentSplit' | t }}</h2></header>
            <section class="rd-list">
              @for (item of paymentMethodSplit; track item.paymentMethodName + item.paymentMode) {
                <div>
                  <span>{{ item.paymentMethodName }}</span>
                  <strong>{{ money(item.amount) }}</strong>
                </div>
              }
            </section>
          </article>
        }

        @if (roomTypePerformance.length) {
          <article class="rd-panel wide">
            <header><h2>{{ 'reports.dashboard.roomTypePerformance' | t }}</h2></header>
            <section class="rd-table-wrap app-list-table-wrap">
              <table class="app-list-table reports-dashboard-grid">
                <thead>
                  <tr>
                    <th>{{ 'reports.dashboard.roomType' | t }}</th>
                    <th>{{ 'reports.dashboard.sold' | t }}</th>
                    <th>{{ 'reports.dashboard.revenue' | t }}</th>
                    <th>{{ 'reports.dashboard.adr' | t }}</th>
                    <th>{{ 'reports.dashboard.revPar' | t }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of roomTypePerformance; track row.roomTypeName) {
                    <tr>
                      <td [attr.data-label]="t('reports.dashboard.roomType', 'Room Type')">{{ row.roomTypeName }}</td>
                      <td [attr.data-label]="t('reports.dashboard.sold', 'Sold')">{{ row.roomsSold }}</td>
                      <td [attr.data-label]="t('reports.dashboard.revenue', 'Revenue')">{{ money(row.roomRevenue) }}</td>
                      <td [attr.data-label]="t('reports.dashboard.adr', 'ADR')">{{ money(row.averageDailyRate) }}</td>
                      <td [attr.data-label]="t('reports.dashboard.revPar', 'RevPAR')">{{ money(row.revenuePerAvailableRoom) }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </section>
          </article>
        }
      </section>

      @if (panelGroups.length) {
        <section class="rd-panels">
          @for (group of panelGroups; track group.labelKey) {
            <article class="rd-panel">
              <header><h2>{{ t(group.labelKey, group.fallbackLabel) }}</h2></header>
              <section class="rd-list">
                @for (item of group.items; track item.entityId || item.primaryText) {
                  <div>
                    <span>
                      {{ item.primaryText }}
                      <em>{{ item.secondaryText || item.status || '' }}</em>
                    </span>
                    <strong>{{ item.amount !== null && item.amount !== undefined ? money(item.amount) : (item.businessDate || '') }}</strong>
                  </div>
                } @empty {
                  <p class="rd-empty">{{ 'reports.noRecordsFound' | t }}</p>
                }
              </section>
            </article>
          }
        </section>
      }
    </section>
  `,
  styles: [`
    :host { display: table-cell; width: auto; height: calc(100vh - 60px); min-width: 0; min-height: 0; vertical-align: top; background: #f3f7fb; }
    .rd-page { display: grid; align-content: start; gap: 12px; width: 100%; height: calc(100vh - 60px); min-width: 0; min-height: 0; box-sizing: border-box; padding: clamp(10px, 1.4vw, 18px); padding-bottom: clamp(110px, 12vh, 150px); overflow-x: hidden; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #91a5b9 #e6edf4; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #f3f7fb; color: #14263b; font-family: Raleway, Arial, sans-serif; }
    .rd-page > * { min-width: 0; }
    .rd-page::-webkit-scrollbar { width: 11px; height: 11px; }
    .rd-page::-webkit-scrollbar-track { background: #e6edf4; }
    .rd-page::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .rd-page::-webkit-scrollbar-thumb:hover { background: #6f849a; }
    .rd-heading { display: flex; justify-content: space-between; gap: 16px; align-items: center; padding: 16px 18px; border: 1px solid #c8d6e5; border-top: 3px solid #0b6770; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .04); }
    .rd-title { display: grid; gap: 5px; min-width: 0; }
    .rd-heading p, .rd-heading h1 { margin: 0; }
    .rd-heading p { color: #0b6770; font-size: 11px; font-weight: 900; text-transform: uppercase; }
    .rd-heading h1 { color: #102b4a; font-size: clamp(20px, 2vw, 28px); font-weight: 800; line-height: 1.15; }
    .rd-meta { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
    .rd-meta span { display: inline-flex; min-height: 24px; align-items: center; border: 1px solid #d4e0eb; background: #f8fbfd; color: #4b6178; padding: 2px 9px; font-size: 12px; font-weight: 800; }
    .rd-heading-actions { display: flex; align-items: center; justify-content: flex-end; gap: 8px; flex-wrap: wrap; }
    .rd-toolbar { display: grid; grid-template-columns: minmax(220px, 1.45fr) repeat(5, minmax(140px, .85fr)) minmax(140px, .7fr); gap: 10px; align-items: end; padding: 12px; border: 1px solid #c8d6e5; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); }
    label { display: grid; min-width: 0; gap: 5px; color: #435872; font-size: 11px; font-weight: 900; }
    input, select { width: 100%; min-width: 0; height: 36px; box-sizing: border-box; border: 1px solid #bac8d8; background: #fff; color: #122338; padding: 0 10px; font: inherit; font-size: 12px; font-weight: 800; }
    input:focus, select:focus { border-color: #0b6770; outline: 2px solid rgba(11, 103, 112, .14); outline-offset: 0; }
    button, a { min-height: 36px; box-sizing: border-box; border: 1px solid #9daec2; background: #fff; color: #102b4a; padding: 8px 12px; font-size: 12px; font-weight: 900; text-align: center; text-decoration: none; white-space: nowrap; }
    button:not(:disabled):hover, a:hover { border-color: #0b6770; background: #eaf5f7; }
    button:disabled { opacity: .48; cursor: not-allowed; }
    .rd-primary { width: 100%; height: 36px; border-color: #073b5c; background: #073b5c; color: #fff; }
    .rd-primary:not(:disabled):hover { background: #052b43; color: #fff; }
    .rd-secondary { min-width: 112px; }
    .rd-alert { padding: 12px 14px; border: 1px solid #e2aaa8; background: #fff5f5; color: #8b2525; font-size: 13px; font-weight: 900; }
    .rd-kpis { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 10px; align-items: stretch; }
    .rd-kpi { display: grid; align-content: space-between; min-height: 104px; padding: 14px 14px 13px; border: 1px solid #c8d6e5; border-top: 4px solid #64748b; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); transition: transform .14s ease, box-shadow .14s ease, border-color .14s ease; }
    .rd-kpi:hover { transform: translateY(-1px); box-shadow: 0 6px 14px rgba(18, 38, 63, .08); }
    .rd-kpi span { color: #5e7188; font-size: 11px; font-weight: 900; text-transform: uppercase; }
    .rd-kpi strong { color: #09233f; font-size: clamp(22px, 1.7vw, 30px); line-height: 1; font-variant-numeric: tabular-nums; }
    .rd-kpi.money { border-top-color: #0f766e; }
    .rd-kpi.warn { border-top-color: #d97706; }
    .rd-kpi.bad { border-top-color: #b91c1c; }
    .rd-kpi.good { border-top-color: #15803d; }
    .rd-warnings { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 10px; }
    .rd-warning { display: grid; gap: 8px; padding: 12px 13px; border: 1px solid #e4c58c; border-left: 4px solid #d97706; background: #fffaf0; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); }
    .rd-warning.LowInventory { border-color: #efb1b1; border-left-color: #b91c1c; background: #fff5f5; }
    .rd-warning section { display: grid; gap: 3px; }
    .rd-warning span { color: #7a4f10; font-size: 11px; font-weight: 900; text-transform: uppercase; }
    .rd-warning strong { color: #14263b; font-size: 13px; font-weight: 900; line-height: 1.25; }
    .rd-warning p { margin: 0; color: #435872; font-size: 12px; font-weight: 800; line-height: 1.4; }
    .rd-warning footer { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .rd-warning footer span { border: 1px solid #e7d5b5; background: #fff; padding: 3px 7px; color: #5f4a22; }
    .rd-grid, .rd-panels { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; align-items: start; }
    .rd-panel { min-width: 0; border: 1px solid #c8d6e5; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); }
    .rd-panel.wide { grid-column: 1 / -1; }
    .rd-panel header { padding: 12px 13px; border-bottom: 1px solid #d9e2ec; background: #fbfdff; }
    .rd-panel h2 { margin: 0; color: #173755; font-size: 15px; font-weight: 900; }
    .rd-bars, .rd-list { display: grid; gap: 9px; padding: 12px; }
    .rd-bar-row { display: grid; grid-template-columns: minmax(92px, 132px) minmax(120px, 1fr) minmax(88px, auto); gap: 10px; align-items: center; color: #425670; font-size: 12px; font-weight: 800; }
    .rd-bar-row div { height: 12px; overflow: hidden; background: #e4ebf2; }
    .rd-bar-row i { display: block; height: 100%; background: #0f766e; }
    .rd-bar-row i.occupancy { background: #2563eb; }
    .rd-bar-row strong { color: #10243a; text-align: right; font-variant-numeric: tabular-nums; }
    .rd-list div { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 9px 0; border-bottom: 1px solid #e7edf4; }
    .rd-list div:last-child { border-bottom: 0; }
    .rd-list span { color: #263e58; font-size: 13px; font-weight: 900; }
    .rd-list em { display: block; margin-top: 2px; color: #6b7d91; font-size: 11px; font-style: normal; font-weight: 800; }
    .rd-list strong { color: #0f2a48; font-size: 13px; text-align: right; font-variant-numeric: tabular-nums; }
    .rd-table-wrap { width: 100%; max-width: 100%; max-height: none; overflow-x: auto; overflow-y: visible; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; background: var(--atithi-list-table-row-background-color, #fff); }
    .rd-table-wrap::-webkit-scrollbar { width: 10px; height: 10px; }
    .rd-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .rd-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .reports-dashboard-grid { min-width: 100%; }
    .reports-dashboard-grid td:not(:first-child),
    .reports-dashboard-grid th:not(:first-child) { text-align: right; }
    .rd-empty { margin: 0; padding: 10px 0; color: #65778a; font-size: 13px; font-weight: 800; }
    @media (max-width: 1320px) {
      .rd-toolbar { grid-template-columns: repeat(3, minmax(160px, 1fr)); }
    }
    @media (max-width: 820px) {
      .rd-heading { flex-direction: column; align-items: stretch; }
      .rd-heading-actions { align-items: stretch; justify-content: stretch; }
      .rd-heading-actions a, .rd-heading-actions button { flex: 1 1 140px; }
      .rd-toolbar, .rd-grid, .rd-panels { grid-template-columns: 1fr; }
      .rd-kpis { grid-template-columns: repeat(2, minmax(0, 1fr)); }
    }
    @media (max-width: 991px) {
      :host { display: block; height: auto; }
      .rd-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
    }
    @media (max-width: 680px) {
      .rd-table-wrap { max-height: none; overflow: visible; padding: 10px; background: #f6f9fc; }
      table, thead, tbody, tr, th, td { display: block; min-width: 0; width: 100%; }
      thead { display: none; }
      tbody { display: grid; gap: 10px; }
      tbody tr { display: grid; border: 1px solid #d2dee9; background: #fff; }
      td { display: flex; justify-content: space-between; gap: 12px; align-items: center; min-height: 34px; box-sizing: border-box; padding: 8px 10px; border-bottom: 1px solid #e7edf4; text-align: right; }
      td::before { content: attr(data-label); color: #5f7187; font-size: 11px; font-weight: 900; text-align: left; }
      td:last-child { border-bottom: 0; }
    }
    @media (max-width: 560px) {
      .rd-page { padding: 8px; padding-bottom: 70px; }
      .rd-heading { padding: 13px; }
      .rd-heading h1 { font-size: 20px; }
      .rd-meta span { width: 100%; box-sizing: border-box; }
      .rd-heading-actions { display: grid; grid-template-columns: 1fr; }
      .rd-toolbar { grid-template-columns: 1fr; }
      .rd-kpis { grid-template-columns: 1fr; }
      .rd-bar-row { grid-template-columns: 1fr; }
      .rd-bar-row strong { text-align: left; }
    }
    @media print {
      .rd-toolbar, .rd-heading-actions { display: none; }
      :host { display: block; height: auto; }
      .rd-page { height: auto; min-height: 0; overflow: visible; background: #fff; padding: 0; }
      .rd-panel, .rd-kpi, .rd-heading { break-inside: avoid; }
      .rd-meta span { border: 0; padding: 0; }
    }
  `],
})
export class ReportsDashboardPageComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly hotelsApi = inject(RateInventoryService);
  private readonly api = inject(ReportsDashboardService);
  private readonly language = inject(LanguageService);
  private readonly translations = inject(TranslationService);
  private readonly subscriptions = new Subscription();
  private dashboardRequest?: Subscription;

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  dashboardType: DashboardType = 'front-desk';
  businessDate = today();
  fromDate = firstDayOfMonth();
  toDate = today();
  groupBy = 'day';
  overlayType = '';
  demandLevel = '';
  loading = false;
  errorMessage = '';
  dashboard: DashboardResponse = null;
  readonly overlayTypeOptions = DEMAND_OVERLAY_TYPE_OPTIONS;
  readonly demandLevelOptions = DEMAND_LEVEL_OPTIONS;

  get title() {
    return this.t(`reports.dashboard.${this.dashboardType}.title`, DASHBOARD_TITLE_FALLBACKS[this.dashboardType]);
  }

  get dashboardTypeLabel() {
    return this.dashboardType === 'front-desk'
      ? this.t('reports.dashboard.operational', 'Operational Dashboard')
      : this.t('reports.dashboard.label', 'Dashboard');
  }

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.id === this.hotelId)?.name ?? this.t('reports.filters.selectHotel', 'Select hotel');
  }

  get isRangeDashboard() {
    return this.dashboardType === 'management' || this.dashboardType === 'revenue';
  }

  get dateLabel() {
    return this.isRangeDashboard ? `${this.fromDate} to ${this.toDate}` : this.businessDate;
  }

  get kpiCards(): KpiCard[] {
    const data = this.dashboard;
    if (!data) return [];
    if (this.dashboardType === 'front-desk') return frontDeskCards((data as FrontDeskDashboardResponse).summary);
    if (this.dashboardType === 'management') return managementCards((data as ManagementDashboardResponse).summary);
    if (this.dashboardType === 'revenue') return revenueCards((data as RevenueDashboardResponse).summary);
    if (this.dashboardType === 'housekeeping') return housekeepingCards(data as HousekeepingDashboardSummaryResponse);
    return maintenanceCards(data as MaintenanceDashboardSummaryResponse);
  }

  get revenueTrend(): RevenueTrend[] {
    if (!this.dashboard || !('revenueTrend' in this.dashboard)) return [];
    return this.dashboard.revenueTrend ?? [];
  }

  get occupancyTrend(): OccupancyTrend[] {
    if (!this.dashboard || !('occupancyTrend' in this.dashboard)) return [];
    return this.dashboard.occupancyTrend ?? [];
  }

  get bookingSourceBreakdown(): BookingSourceBreakdown[] {
    if (!this.dashboard || !('bookingSourceBreakdown' in this.dashboard)) return [];
    return this.dashboard.bookingSourceBreakdown ?? [];
  }

  get paymentMethodSplit(): PaymentMethodSplit[] {
    if (!this.dashboard || !('paymentMethodSplit' in this.dashboard)) return [];
    return this.dashboard.paymentMethodSplit ?? [];
  }

  get roomTypePerformance(): RoomTypePerformance[] {
    if (!this.dashboard || !('roomTypePerformance' in this.dashboard)) return [];
    return this.dashboard.roomTypePerformance ?? [];
  }

  get demandWarnings(): DemandCalendarWarning[] {
    if (!this.dashboard || !('demandWarnings' in this.dashboard)) return [];
    return this.dashboard.demandWarnings ?? [];
  }

  get maxRevenue() {
    return Math.max(...this.revenueTrend.map(item => item.totalRevenue), 0);
  }

  get panelGroups(): { labelKey: string; fallbackLabel: string; items: DashboardPanelItem[] }[] {
    if (!this.dashboard || this.dashboardType !== 'front-desk') return [];
    const data = this.dashboard as FrontDeskDashboardResponse;
    return [
      { labelKey: 'reports.dashboard.panel.todayArrivals', fallbackLabel: 'Today Arrivals', items: data.arrivals },
      { labelKey: 'reports.dashboard.panel.todayDepartures', fallbackLabel: 'Today Departures', items: data.departures },
      { labelKey: 'reports.dashboard.panel.inHouseGuests', fallbackLabel: 'In-house Guests', items: data.inHouseGuests },
      { labelKey: 'reports.dashboard.panel.dirtyRooms', fallbackLabel: 'Dirty Rooms', items: data.dirtyRooms },
      { labelKey: 'reports.dashboard.panel.pendingPayments', fallbackLabel: 'Pending Payments', items: data.pendingPayments },
      { labelKey: 'reports.dashboard.panel.maintenanceAlerts', fallbackLabel: 'Maintenance Alerts', items: data.maintenanceAlerts },
    ];
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  kpiLabel(card: KpiCard) {
    return this.t(card.labelKey, card.fallbackLabel);
  }

  ngOnInit() {
    this.subscriptions.add(combineLatest([this.route.paramMap, this.route.data ?? of({})]).subscribe(([params, data]) => {
      const routeDataDashboardType = typeof data['dashboardType'] === 'string' ? data['dashboardType'] : null;
      this.dashboardType = normalizeDashboardType(params.get('dashboardType') ?? routeDataDashboardType);
      if (this.hotelId) this.load();
    }));
    this.loadHotels();
  }

  ngOnDestroy() {
    this.dashboardRequest?.unsubscribe();
    this.subscriptions.unsubscribe();
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.dashboard = null;
    if (this.hotelId) this.load();
  }

  load() {
    if (!this.hotelId) return;
    this.dashboardRequest?.unsubscribe();
    this.loading = true;
    this.errorMessage = '';
    const next = {
      next: (response: DashboardResponse) => {
        this.dashboard = response;
        this.loading = false;
      },
      error: (error: unknown) => {
        this.errorMessage = apiMessage(error, this.t('reports.error.loadDashboard', 'Unable to load dashboard.'));
        this.loading = false;
      },
    };

    let request: Observable<DashboardResponse>;
    if (this.dashboardType === 'management') {
      request = this.api.managementDashboard(this.hotelId, this.rangeQuery());
    } else if (this.dashboardType === 'revenue') {
      request = this.api.revenueDashboard(this.hotelId, { ...this.rangeQuery(), groupBy: this.groupBy });
    } else if (this.dashboardType === 'housekeeping') {
      request = this.api.housekeepingSummary(this.hotelId, { businessDate: this.businessDate });
    } else if (this.dashboardType === 'maintenance') {
      request = this.api.maintenanceSummary(this.hotelId, { businessDate: this.businessDate });
    } else {
      request = this.api.frontDeskDashboard(this.hotelId, { businessDate: this.businessDate });
    }
    this.dashboardRequest = request.subscribe(next);
  }

  exportSummary() {
    window.print();
  }

  barWidth(value: number, max: number) {
    if (!max) return 0;
    return Math.max(4, Math.min(100, (value / max) * 100));
  }

  money(value: number | null | undefined) {
    return new Intl.NumberFormat(this.language.currentLanguage, { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value ?? 0);
  }

  number(value: number | null | undefined) {
    return new Intl.NumberFormat(this.language.currentLanguage, { maximumFractionDigits: 2 }).format(value ?? 0);
  }

  private loadHotels() {
    this.hotelsApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        if (this.hotelId) this.load();
        else this.errorMessage = this.t('reports.error.noHotels', 'No active hotels are available.');
      },
      error: error => this.errorMessage = apiMessage(error, this.t('reports.error.loadHotels', 'Unable to load hotels.')),
    });
  }

  private rangeQuery() {
    return {
      fromDate: this.fromDate,
      toDate: this.toDate,
      overlayType: this.overlayType || null,
      demandLevel: this.demandLevel || null,
    };
  }
}

const DASHBOARD_TITLE_FALLBACKS: Record<DashboardType, string> = {
  'front-desk': 'Front Desk Dashboard',
  management: 'Management Dashboard',
  revenue: 'Revenue Dashboard',
  housekeeping: 'Housekeeping Dashboard',
  maintenance: 'Maintenance Dashboard',
};

const DEMAND_OVERLAY_TYPE_OPTIONS = [
  { value: 'Holiday', label: 'Holiday' },
  { value: 'Season', label: 'Season' },
  { value: 'Event', label: 'Event' },
  { value: 'LongWeekend', label: 'Long Weekend' },
];

const DEMAND_LEVEL_OPTIONS = [
  { value: 'Low', label: 'Low' },
  { value: 'Normal', label: 'Normal' },
  { value: 'High', label: 'High' },
  { value: 'Peak', label: 'Peak' },
];

function normalizeDashboardType(value: string | null): DashboardType {
  return value === 'management' || value === 'revenue' || value === 'housekeeping' || value === 'maintenance'
    ? value
    : 'front-desk';
}

function today() {
  return new Date().toISOString().slice(0, 10);
}

function firstDayOfMonth() {
  const date = new Date();
  return new Date(date.getFullYear(), date.getMonth(), 1).toISOString().slice(0, 10);
}

function money(value: number) {
  return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value ?? 0);
}

function frontDeskCards(summary: FrontDeskDashboardResponse['summary']): KpiCard[] {
  return [
    kpi('reports.kpi.arrivals', 'Arrivals', String(summary.arrivals || 0), 'good', 'arrival-report'),
    kpi('reports.kpi.departures', 'Departures', String(summary.departures || 0), 'good', 'departure-report'),
    kpi('reports.kpi.inHouse', 'In-house', String(summary.inHouseGuests || 0), 'good', 'in-house-guest-report'),
    kpi('reports.kpi.pendingCheckIns', 'Pending Check-ins', String(summary.pendingCheckIns || 0), 'warn', 'arrival-report'),
    kpi('reports.kpi.pendingCheckouts', 'Pending Checkouts', String(summary.pendingCheckouts || 0), 'warn', 'departure-report'),
    kpi('reports.kpi.unassignedRooms', 'Unassigned Rooms', String(summary.unassignedRooms || 0), 'bad', 'arrival-report'),
    kpi('reports.kpi.balanceDue', 'Balance Due', money(summary.balanceDueAmount || 0), 'money', 'balance-due-report'),
    kpi('reports.kpi.noShowPending', 'No-show Pending', String(summary.noShowPending || 0), 'bad', 'no-show-report'),
    kpi('reports.kpi.availableRooms', 'Available Rooms', String(summary.availableRooms || 0), 'good', 'daily-occupancy-report'),
  ];
}

function managementCards(summary: ManagementDashboardResponse['summary']): KpiCard[] {
  return [
    kpi('reports.kpi.bookings', 'Bookings', String(summary.totalBookings || 0), 'good', 'booking-report'),
    kpi('reports.kpi.occupancy', 'Occupancy', `${summary.occupancyPercentage || 0}%`, 'good', 'daily-occupancy-report'),
    kpi('reports.kpi.roomRevenue', 'Room Revenue', money(summary.roomRevenue || 0), 'money', 'invoice-report'),
    kpi('reports.kpi.extraRevenue', 'Extra Revenue', money(summary.extraRevenue || 0), 'money', 'invoice-report'),
    kpi('reports.kpi.paidAmount', 'Paid Amount', money(summary.paidAmount || 0), 'money', 'payment-collection-report'),
    kpi('reports.kpi.balance', 'Balance', money(summary.balanceAmount || 0), 'warn', 'balance-due-report'),
    kpi('reports.kpi.cancellations', 'Cancellations', String(summary.cancelledBookings || 0), 'bad', 'cancellation-report'),
    kpi('reports.kpi.noShows', 'No-shows', String(summary.noShowBookings || 0), 'bad', 'no-show-report'),
    kpi('reports.kpi.adr', 'ADR', money(summary.averageDailyRate || 0), 'money'),
    kpi('reports.kpi.revPar', 'RevPAR', money(summary.revenuePerAvailableRoom || 0), 'money'),
  ];
}

function revenueCards(summary: RevenueDashboardResponse['summary']): KpiCard[] {
  return [
    kpi('reports.kpi.roomRevenue', 'Room Revenue', money(summary.roomRevenue || 0), 'money', 'invoice-report'),
    kpi('reports.kpi.extraRevenue', 'Extra Revenue', money(summary.extraRevenue || 0), 'money', 'invoice-report'),
    kpi('reports.kpi.invoiceRevenue', 'Invoice Revenue', money(summary.invoiceRevenue || 0), 'money', 'invoice-report'),
    kpi('reports.kpi.taxAmount', 'Tax Amount', money(summary.taxAmount || 0), 'money', 'tax-report'),
    kpi('reports.kpi.collections', 'Collections', money(summary.paymentCollection || 0), 'good', 'payment-collection-report'),
    kpi('reports.kpi.refunds', 'Refunds', money(summary.refundAmount || 0), 'warn', 'payment-collection-report'),
    kpi('reports.kpi.outstanding', 'Outstanding', money(summary.outstandingBalance || 0), 'bad', 'balance-due-report'),
  ];
}

function housekeepingCards(summary: HousekeepingDashboardSummaryResponse): KpiCard[] {
  return [
    kpi('reports.kpi.dirtyRooms', 'Dirty Rooms', String(summary.dirtyRooms || 0), 'warn', 'housekeeping-task-report'),
    kpi('reports.kpi.inCleaning', 'In Cleaning', String(summary.inCleaningRooms || 0), 'warn', 'housekeeping-task-report'),
    kpi('reports.kpi.cleanRooms', 'Clean Rooms', String(summary.cleanRooms || 0), 'good'),
    kpi('reports.kpi.inspectedRooms', 'Inspected Rooms', String(summary.inspectedRooms || 0), 'good'),
    kpi('reports.kpi.pendingTasks', 'Pending Tasks', String(summary.pendingTasks || 0), 'warn', 'housekeeping-task-report'),
    kpi('reports.kpi.assignedTasks', 'Assigned Tasks', String(summary.assignedTasks || 0), 'good', 'housekeeping-task-report'),
    kpi('reports.kpi.completedTasks', 'Completed Tasks', String(summary.completedTasks || 0), 'good', 'housekeeping-task-report'),
    kpi('reports.kpi.failedInspections', 'Failed Inspections', String(summary.failedInspections || 0), 'bad', 'housekeeping-task-report'),
  ];
}

function maintenanceCards(summary: MaintenanceDashboardSummaryResponse): KpiCard[] {
  return [
    kpi('reports.kpi.openRequests', 'Open Requests', String(summary.openRequests || 0), 'warn', 'maintenance-request-report'),
    kpi('reports.kpi.assigned', 'Assigned', String(summary.assignedRequests || 0), 'good', 'maintenance-request-report'),
    kpi('reports.kpi.inProgress', 'In Progress', String(summary.inProgressRequests || 0), 'warn', 'maintenance-request-report'),
    kpi('reports.kpi.completed', 'Completed', String(summary.completedRequests || 0), 'good', 'maintenance-request-report'),
    kpi('reports.kpi.urgent', 'Urgent', String(summary.urgentRequests || 0), 'bad', 'maintenance-request-report'),
    kpi('reports.kpi.outOfService', 'Out of Service', String(summary.outOfServiceRooms || 0), 'bad'),
    kpi('reports.kpi.outOfOrder', 'Out of Order', String(summary.outOfOrderRooms || 0), 'bad'),
    kpi('reports.kpi.avgResolution', 'Avg Resolution', `${summary.averageResolutionHours || 0}h`, 'good'),
  ];
}

function kpi(labelKey: string, fallbackLabel: string, value: string, tone: string, reportCode?: string): KpiCard {
  return { labelKey, fallbackLabel, value, tone, reportCode };
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
