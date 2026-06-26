import { CommonModule } from '@angular/common';
import { Component, ElementRef, OnDestroy, OnInit, ViewChild, inject } from '@angular/core';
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
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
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
  imports: [CommonModule, FormsModule, RouterLink, PmsScreenLoaderComponent, TranslatePipe],
  template: `
    <section class="rd-page pms-page">
      <header class="rd-heading">
        <section class="rd-title">
          <p>{{ dashboardTypeLabel }}</p>
          <h1>{{ title }}</h1>
          <section class="rd-meta">
            <span>{{ selectedHotelName }}</span>
            <span>{{ dateLabel }}</span>
            @if (dashboardType === 'revenue') {
              <span>{{ t('reports.filters.groupBy', 'Group By') }}: {{ groupByLabel }}</span>
            }
            @if (isRangeDashboard) {
              <span>{{ t('reports.filters.overlayType', 'Demand Overlay') }}: {{ overlayType || t('reports.filters.allDemandDates', 'All demand dates') }}</span>
              <span>{{ t('reports.filters.demandLevel', 'Demand Level') }}: {{ demandLevel || t('reports.filters.allDemandLevels', 'All demand levels') }}</span>
            }
            <span>{{ t('reports.dashboard.kpiCount', '{count} KPIs', { count: kpiCards.length }) }}</span>
          </section>
        </section>
        <section class="rd-heading-actions">
          <a class="rd-secondary" routerLink="/admin/reports/booking-report">{{ 'reports.common.reports' | t }}</a>
          <button class="rd-primary rd-heading-refresh" type="button" (click)="load()" [disabled]="!hotelId || loading">
            {{ loading ? ('common.refreshing' | t) : ('common.refresh' | t) }}
          </button>
          <button class="rd-secondary" type="button" (click)="exportSummary()" [disabled]="!dashboard">{{ 'reports.actions.exportSummary' | t }}</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="rd-alert">{{ errorMessage }}</section>
      }

      @if (loading) {
        <app-pms-screen-loader
          [message]="t('common.loading', 'Loading')"
          [subtext]="t('reports.dashboard.loadingSubtext', 'Preparing dashboard data.')">
        </app-pms-screen-loader>
      }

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
          <article class="rd-panel wide rd-panel-table">
            <section class="scroll-columns" aria-label="Room type performance column controls">
              <button type="button" class="scroll-button" (click)="scrollRoomTypeColumns('left')">
                <span class="scroll-icon" aria-hidden="true">&laquo;</span>
                <span class="scroll-text">Scroll Columns</span>
              </button>
              <div class="worksheet-title">{{ 'reports.dashboard.roomTypePerformance' | t }}</div>
              <button type="button" class="scroll-button" (click)="scrollRoomTypeColumns('right')">
                <span class="scroll-text">Scroll Columns</span>
                <span class="scroll-icon" aria-hidden="true">&raquo;</span>
              </button>
            </section>
            <section class="rd-table-wrap pms-grid-wrap" #roomTypeTableWrap>
              <table class="pms-table reports-dashboard-grid" [style.min-width.px]="920">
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
    :host { display: block; width: auto; height: calc(100vh - var(--erp-topbar-height, 44px)); min-width: 0; min-height: 0; background: #f4f4f4; }
    .rd-page { position: relative; display: grid; align-content: start; gap: 10px; width: 100%; height: calc(100vh - var(--erp-topbar-height, 44px)); min-width: 0; min-height: 0; box-sizing: border-box; padding: 0 10px 14px; overflow-x: hidden; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #8da9b8 #edf2f5; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #f4f4f4; color: #111; font: 12px/1.25 Arial, Helvetica, sans-serif; }
    .rd-page > * { min-width: 0; }
    .rd-page::-webkit-scrollbar { width: 10px; height: 10px; }
    .rd-page::-webkit-scrollbar-track { background: #edf2f5; }
    .rd-page::-webkit-scrollbar-thumb { border: 2px solid #edf2f5; border-radius: 999px; background: #8da9b8; }
    .rd-page::-webkit-scrollbar-thumb:hover { background: #6f849a; }
    .rd-heading { display: flex; justify-content: space-between; gap: 14px; align-items: center; padding: 10px 12px; border: 1px solid #b9c0c4; background: #fff; box-shadow: 0 1px 2px rgba(0, 0, 0, 0.06); }
    .rd-title { display: grid; gap: 4px; min-width: 0; }
    .rd-heading p, .rd-heading h1 { margin: 0; }
    .rd-heading p { color: #005a8f; font-size: 11px; font-weight: 700; text-transform: uppercase; }
    .rd-heading h1 { color: #0d2b45; font-size: clamp(20px, 2vw, 26px); font-weight: 700; line-height: 1.1; }
    .rd-meta { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .rd-meta span { display: inline-flex; min-height: 24px; align-items: center; border: 1px solid #cfd7dc; background: #f8fbfd; color: #4b5960; padding: 2px 8px; font-size: 11px; font-weight: 700; }
    .rd-heading-actions { display: flex; align-items: center; justify-content: flex-end; gap: 8px; flex-wrap: wrap; }
    .rd-heading-refresh { width: auto; min-width: 112px; }
    .rd-toolbar { display: grid; grid-template-columns: minmax(220px, 1.45fr) repeat(5, minmax(140px, .85fr)) minmax(140px, .7fr); gap: 8px 10px; align-items: end; padding: 8px; border: 1px solid #b9c0c4; background: #f7f7f7; box-shadow: none; }
    label { display: grid; min-width: 0; gap: 4px; color: #333; font-size: 11px; font-weight: 700; }
    input, select { width: 100%; min-width: 0; min-height: 28px; box-sizing: border-box; border: 1px solid #b9c0c4; background: #fff; color: #111; padding: 4px 7px; font: 12px/1.25 Arial, Helvetica, sans-serif; }
    input:focus, select:focus { border-color: #0097c9; outline: 2px solid rgba(0, 151, 201, 0.18); outline-offset: 0; }
    button, a { min-height: 30px; box-sizing: border-box; border: 1px solid #9eb1bb; background: linear-gradient(#fff, #eef2f4); color: #005a7f; padding: 0 12px; font-size: 11px; font-weight: 700; text-align: center; text-decoration: none; white-space: nowrap; cursor: pointer; }
    button:not(:disabled):hover, a:hover { border-color: #4ba5d8; background: #d9f0fb; }
    button:disabled { opacity: .55; cursor: default; }
    .rd-primary { width: 100%; border-color: #0078b7; background: #0078b7; color: #fff; }
    .rd-primary:not(:disabled):hover { background: #096a9c; color: #fff; }
    .rd-secondary { min-width: 112px; }
    .rd-alert { padding: 8px 10px; border: 1px solid #e2aaa8; background: #fff5f5; color: #8b2525; font-size: 12px; font-weight: 700; }
    .rd-kpis { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 10px; align-items: stretch; }
    .rd-kpi { display: grid; align-content: space-between; min-height: 92px; padding: 12px 13px; border: 1px solid #b9c0c4; border-top: 2px solid #64748b; background: #fff; box-shadow: 0 1px 2px rgba(0, 0, 0, 0.04); transition: transform .14s ease, box-shadow .14s ease, border-color .14s ease; }
    .rd-kpi:hover { transform: translateY(-1px); box-shadow: 0 4px 12px rgba(0, 0, 0, 0.07); }
    .rd-kpi span { color: #5e7188; font-size: 11px; font-weight: 700; text-transform: uppercase; }
    .rd-kpi strong { color: #09233f; font-size: clamp(21px, 1.6vw, 28px); line-height: 1; font-variant-numeric: tabular-nums; }
    .rd-kpi.money { border-top-color: #0078b7; }
    .rd-kpi.warn { border-top-color: #d97706; }
    .rd-kpi.bad { border-top-color: #b91c1c; }
    .rd-kpi.good { border-top-color: #2f8f49; }
    .rd-warnings { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 10px; }
    .rd-warning { display: grid; gap: 8px; padding: 10px 12px; border: 1px solid #e4c58c; border-left: 3px solid #d97706; background: #fffaf0; box-shadow: 0 1px 2px rgba(0, 0, 0, 0.03); }
    .rd-warning.LowInventory { border-color: #efb1b1; border-left-color: #b91c1c; background: #fff5f5; }
    .rd-warning section { display: grid; gap: 3px; }
    .rd-warning span { color: #7a4f10; font-size: 11px; font-weight: 700; text-transform: uppercase; }
    .rd-warning strong { color: #14263b; font-size: 13px; font-weight: 700; line-height: 1.25; }
    .rd-warning p { margin: 0; color: #435872; font-size: 12px; font-weight: 700; line-height: 1.4; }
    .rd-warning footer { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
    .rd-warning footer span { border: 1px solid #e7d5b5; background: #fff; padding: 3px 7px; color: #5f4a22; }
    .rd-grid, .rd-panels { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; align-items: start; }
    .rd-panel { min-width: 0; border: 1px solid #b9c0c4; background: #fff; box-shadow: 0 1px 2px rgba(0, 0, 0, 0.05); }
    .rd-panel.wide { grid-column: 1 / -1; }
    .rd-panel header { padding: 10px 12px; border-bottom: 1px solid #c7c7c7; background: #f7f7f7; }
    .rd-panel h2 { margin: 0; color: #173755; font-size: 14px; font-weight: 700; }
    .rd-bars, .rd-list { display: grid; gap: 8px; padding: 10px 12px; }
    .rd-bar-row { display: grid; grid-template-columns: minmax(92px, 132px) minmax(120px, 1fr) minmax(88px, auto); gap: 10px; align-items: center; color: #425670; font-size: 12px; font-weight: 700; }
    .rd-bar-row div { height: 12px; overflow: hidden; background: #e4ebf2; }
    .rd-bar-row i { display: block; height: 100%; background: #0078b7; }
    .rd-bar-row i.occupancy { background: #2f8f49; }
    .rd-bar-row strong { color: #10243a; text-align: right; font-variant-numeric: tabular-nums; }
    .rd-list div { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 8px 0; border-bottom: 1px solid #e7edf4; }
    .rd-list div:last-child { border-bottom: 0; }
    .rd-list span { color: #263e58; font-size: 13px; font-weight: 700; }
    .rd-list em { display: block; margin-top: 2px; color: #6b7d91; font-size: 11px; font-style: normal; font-weight: 700; }
    .rd-list strong { color: #0f2a48; font-size: 13px; text-align: right; font-variant-numeric: tabular-nums; }
    .rd-panel-table { overflow: hidden; }
    .scroll-columns { display: flex; height: 38px; flex: 0 0 38px; align-items: center; justify-content: space-between; gap: 8px; padding: 0 5px; border-bottom: 1px solid #aeb4b8; background: #f7f7f7; }
    .scroll-button { display: inline-flex; width: 124px; height: 32px; align-items: center; justify-content: center; gap: 5px; padding: 0 9px; border: 1px solid #8cc7eb; border-radius: 4px; background: #e8f5fc; color: #005f92; cursor: pointer; font: inherit; font-weight: 700; line-height: 1; white-space: nowrap; }
    .scroll-button:hover, .scroll-button:focus-visible { border-color: #4ba5d8; background: #d9f0fb; outline: 2px solid #bfe6f8; outline-offset: 1px; }
    .scroll-icon { display: inline-flex; align-items: center; color: #0088c9; font-size: 25px; font-weight: 700; line-height: 1; }
    .scroll-text { display: inline-flex; align-items: center; font-size: 11px; line-height: 1; }
    .worksheet-title { flex: 1 1 auto; min-width: 0; color: #005a8f; font-size: 16px; font-weight: 500; text-align: center; }
    .rd-table-wrap { width: 100%; max-width: 100%; max-height: none; overflow-x: auto; overflow-y: visible; border: 0; border-radius: 0; background: #fff; scrollbar-color: #8da9b8 #edf2f5; scrollbar-width: thin; }
    .rd-table-wrap::-webkit-scrollbar { width: 10px; height: 10px; }
    .rd-table-wrap::-webkit-scrollbar-track { background: #edf2f5; }
    .rd-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #edf2f5; border-radius: 999px; background: #8da9b8; }
    .reports-dashboard-grid { min-width: 100%; }
    .reports-dashboard-grid th { position: static; height: 38px; padding: 0 10px; border-right: 1px solid #bfc3c6; border-bottom: 1px solid #bfc3c6; background: #f7f7f7; color: #111; font-size: 11px; font-weight: 700; white-space: nowrap; }
    .reports-dashboard-grid td { height: 34px; padding: 0 10px; border-right: 1px solid #c7c7c7; border-bottom: 1px solid #c7c7c7; color: #111; font-size: 11px; font-weight: 600; white-space: nowrap; }
    .reports-dashboard-grid tbody tr:nth-child(even) { background: #f3f3f3; }
    .reports-dashboard-grid tbody tr:hover { background: #eaf4fa; }
    .reports-dashboard-grid td:not(:first-child),
    .reports-dashboard-grid th:not(:first-child) { text-align: right; }
    .reports-dashboard-grid th:last-child,
    .reports-dashboard-grid td:last-child { border-right: 0; }
    .rd-empty { margin: 0; padding: 10px 0; color: #65778a; font-size: 12px; font-weight: 700; }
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
    @media (max-width: 991px) { :host { height: auto; } .rd-page { height: auto; min-height: calc(100vh - var(--erp-topbar-height, 44px)); overflow: visible; } }
    @media (max-width: 680px) {
      .scroll-columns { display: none; }
      .rd-table-wrap { max-height: none; overflow: visible; padding: 10px; background: #f6f9fc; }
      .reports-dashboard-grid, .reports-dashboard-grid thead, .reports-dashboard-grid tbody, .reports-dashboard-grid tr, .reports-dashboard-grid th, .reports-dashboard-grid td { display: block; min-width: 0; width: 100%; }
      .reports-dashboard-grid thead { display: none; }
      .reports-dashboard-grid tbody { display: grid; gap: 10px; }
      .reports-dashboard-grid tbody tr { display: grid; border: 1px solid #d2dee9; background: #fff; }
      .reports-dashboard-grid td { display: flex; justify-content: space-between; gap: 12px; align-items: center; min-height: 34px; box-sizing: border-box; padding: 8px 10px; border-right: 0; border-bottom: 1px solid #e7edf4; text-align: right; white-space: normal; }
      .reports-dashboard-grid td::before { content: attr(data-label); color: #5f7187; font-size: 11px; font-weight: 700; text-align: left; }
      .reports-dashboard-grid td:last-child { border-bottom: 0; }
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
      .rd-toolbar, .rd-heading-actions, .scroll-columns { display: none; }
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
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private readonly subscriptions = new Subscription();
  private dashboardRequest?: Subscription;
  private unregisterShellFilters: (() => void) | null = null;
  @ViewChild('roomTypeTableWrap') private roomTypeTableWrap?: ElementRef<HTMLElement>;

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

  get groupByLabel() {
    return this.t(`reports.groupBy.${this.groupBy}`, this.groupBy);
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
      this.registerShellFilters();
      if (this.hotelId) this.load();
    }));
    this.loadHotels();
  }

  ngOnDestroy() {
    this.dashboardRequest?.unsubscribe();
    this.unregisterShellFilters?.();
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

  scrollRoomTypeColumns(direction: 'left' | 'right') {
    const target = this.roomTypeTableWrap?.nativeElement;
    if (!target) {
      return;
    }

    const distance = Math.max(320, Math.floor(target.clientWidth * 0.72));
    target.scrollBy({
      left: direction === 'left' ? -distance : distance,
      behavior: 'smooth',
    });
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
    this.loading = true;
    this.errorMessage = '';
    this.hotelsApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        if (!this.hotelId || !hotels.some(hotel => hotel.id === this.hotelId)) {
          this.hotelId = hotels[0]?.id ?? '';
        }
        this.registerShellFilters();
        if (this.hotelId) this.load();
        else {
          this.errorMessage = this.t('reports.error.noHotels', 'No active hotels are available.');
          this.loading = false;
        }
      },
      error: error => {
        this.errorMessage = apiMessage(error, this.t('reports.error.loadHotels', 'Unable to load hotels.'));
        this.loading = false;
      },
    });
  }

  private registerShellFilters() {
    const config = this.dashboardShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private dashboardShellFilterConfig(): ShellTopFilterConfig {
    const rangeFields = this.isRangeDashboard
      ? [
          {
            id: 'fromDate',
            label: this.t('reports.filters.fromDate', 'From Date'),
            type: 'date' as const,
            defaultValue: firstDayOfMonth(),
            countAsActive: false,
            width: 'sm' as const,
          },
          {
            id: 'toDate',
            label: this.t('reports.filters.toDate', 'To Date'),
            type: 'date' as const,
            defaultValue: today(),
            countAsActive: false,
            width: 'sm' as const,
          },
          ...(this.dashboardType === 'revenue'
            ? [{
                id: 'groupBy',
                label: this.t('reports.filters.groupBy', 'Group By'),
                type: 'select' as const,
                options: this.groupByOptions(),
                defaultValue: 'day',
                countAsActive: false,
                width: 'sm' as const,
              }]
            : []),
          {
            id: 'overlayType',
            label: this.t('reports.filters.overlayType', 'Demand Overlay'),
            type: 'select' as const,
            options: [
              { label: this.t('reports.filters.allDemandDates', 'All demand dates'), value: '' },
              ...this.overlayTypeOptions,
            ],
          },
          {
            id: 'demandLevel',
            label: this.t('reports.filters.demandLevel', 'Demand Level'),
            type: 'select' as const,
            options: [
              { label: this.t('reports.filters.allDemandLevels', 'All demand levels'), value: '' },
              ...this.demandLevelOptions,
            ],
          },
        ]
      : [{
          id: 'businessDate',
          label: this.t('reports.filters.businessDate', 'Business Date'),
          type: 'date' as const,
          defaultValue: today(),
          countAsActive: false,
          width: 'sm' as const,
        }];

    return {
      screenId: 'reports-dashboard',
      title: this.title,
      fields: [
        {
          id: 'hotelId',
          label: this.t('reports.filters.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          defaultValue: this.hotelId || this.hotels[0]?.id || '',
          countAsActive: false,
          width: 'lg',
        },
        ...rangeFields,
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return this.hotels.map(hotel => ({ label: hotel.name, value: hotel.id }));
  }

  private groupByOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('reports.groupBy.day', 'Day'), value: 'day' },
      { label: this.t('reports.groupBy.week', 'Week'), value: 'week' },
      { label: this.t('reports.groupBy.month', 'Month'), value: 'month' },
    ];
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId,
      businessDate: this.businessDate,
      fromDate: this.fromDate,
      toDate: this.toDate,
      groupBy: this.groupBy,
      overlayType: this.overlayType,
      demandLevel: this.demandLevel,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues) {
    this.hotelId = values['hotelId'] || this.hotelId || this.hotels[0]?.id || '';
    this.businessDate = values['businessDate'] || today();
    this.fromDate = values['fromDate'] || firstDayOfMonth();
    this.toDate = values['toDate'] || today();
    this.groupBy = values['groupBy'] || 'day';
    this.overlayType = values['overlayType'] || '';
    this.demandLevel = values['demandLevel'] || '';
    this.dashboard = null;
    this.registerShellFilters();

    if (this.hotelId) {
      this.load();
    }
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
