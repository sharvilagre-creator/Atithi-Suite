import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import type { RateInventoryLookup } from '../../core/models/rate-inventory.model';
import type {
  BookingSourceBreakdown,
  DashboardPanelItem,
  DashboardType,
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
import { RateInventoryService } from '../../core/services/rate-inventory.service';
import { ReportsDashboardService } from '../../core/services/reports-dashboard.service';

type DashboardResponse =
  ManagementDashboardResponse |
  FrontDeskDashboardResponse |
  RevenueDashboardResponse |
  HousekeepingDashboardSummaryResponse |
  MaintenanceDashboardSummaryResponse |
  null;

interface KpiCard {
  label: string;
  value: string;
  tone: string;
  reportCode?: string;
}

@Component({
  selector: 'app-reports-dashboard-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="rd-page">
      <header class="rd-heading">
        <section class="rd-title">
          <p>{{ dashboardTypeLabel }}</p>
          <h1>{{ title }}</h1>
          <section class="rd-meta">
            <span>{{ selectedHotelName }}</span>
            <span>{{ dateLabel }}</span>
            <span>{{ kpiCards.length }} KPIs</span>
          </section>
        </section>
        <section class="rd-heading-actions">
          <a class="rd-secondary" routerLink="/admin/reports/booking-report">Reports</a>
          <button class="rd-secondary" type="button" (click)="exportSummary()" [disabled]="!dashboard">Export Summary</button>
        </section>
      </header>

      @if (errorMessage) {
        <section class="rd-alert">{{ errorMessage }}</section>
      }

      <section class="rd-toolbar" aria-label="Dashboard filters">
        <label>
          <span>Hotel</span>
          <select [(ngModel)]="hotelId" (ngModelChange)="hotelChanged($event)">
            <option value="">Select hotel</option>
            @for (hotel of hotels; track hotel.id) {
              <option [value]="hotel.id">{{ hotel.name }}</option>
            }
          </select>
        </label>

        @if (isRangeDashboard) {
          <label>
            <span>From Date</span>
            <input type="date" [(ngModel)]="fromDate" />
          </label>
          <label>
            <span>To Date</span>
            <input type="date" [(ngModel)]="toDate" />
          </label>
          @if (dashboardType === 'revenue') {
            <label>
              <span>Group By</span>
              <select [(ngModel)]="groupBy">
                <option value="day">Day</option>
                <option value="week">Week</option>
                <option value="month">Month</option>
              </select>
            </label>
          }
        } @else {
          <label>
            <span>Business Date</span>
            <input type="date" [(ngModel)]="businessDate" />
          </label>
        }

        <button class="rd-primary" type="button" (click)="load()" [disabled]="!hotelId || loading">
          {{ loading ? 'Refreshing' : 'Refresh' }}
        </button>
      </section>

      <section class="rd-kpis">
        @for (card of kpiCards; track card.label) {
          <a class="rd-kpi" [ngClass]="card.tone" [routerLink]="card.reportCode ? ['/admin/reports', card.reportCode] : null">
            <span>{{ card.label }}</span>
            <strong>{{ card.value }}</strong>
          </a>
        }
      </section>

      <section class="rd-grid">
        @if (revenueTrend.length) {
          <article class="rd-panel">
            <header><h2>Revenue Trend</h2></header>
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
            <header><h2>Occupancy Trend</h2></header>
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
            <header><h2>Booking Sources</h2></header>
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
            <header><h2>Payment Split</h2></header>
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
            <header><h2>Room Type Performance</h2></header>
            <section class="rd-table-wrap">
              <table>
                <thead>
                  <tr><th>Room Type</th><th>Sold</th><th>Revenue</th><th>ADR</th><th>RevPAR</th></tr>
                </thead>
                <tbody>
                  @for (row of roomTypePerformance; track row.roomTypeName) {
                    <tr>
                      <td data-label="Room Type">{{ row.roomTypeName }}</td>
                      <td data-label="Sold">{{ row.roomsSold }}</td>
                      <td data-label="Revenue">{{ money(row.roomRevenue) }}</td>
                      <td data-label="ADR">{{ money(row.averageDailyRate) }}</td>
                      <td data-label="RevPAR">{{ money(row.revenuePerAvailableRoom) }}</td>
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
          @for (group of panelGroups; track group.label) {
            <article class="rd-panel">
              <header><h2>{{ group.label }}</h2></header>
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
                  <p class="rd-empty">No records</p>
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
    .rd-page { display: grid; align-content: start; gap: 12px; width: 100%; height: calc(100vh - 60px); min-width: 0; min-height: 0; box-sizing: border-box; padding: clamp(10px, 1.4vw, 18px); padding-bottom: clamp(110px, 12vh, 150px); overflow-x: auto; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #91a5b9 #e6edf4; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #f3f7fb; color: #14263b; font-family: Raleway, Arial, sans-serif; }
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
    .rd-toolbar { display: grid; grid-template-columns: minmax(240px, 1.5fr) repeat(3, minmax(150px, .9fr)) minmax(150px, .7fr); gap: 10px; align-items: end; padding: 12px; border: 1px solid #c8d6e5; background: #fff; box-shadow: 0 1px 2px rgba(18, 38, 63, .03); }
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
    .rd-table-wrap { width: 100%; max-width: 100%; max-height: min(58vh, 620px); overflow: auto; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .rd-table-wrap::-webkit-scrollbar { width: 10px; height: 10px; }
    .rd-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .rd-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    table { width: 100%; min-width: max(760px, 100%); border-collapse: collapse; }
    th, td { padding: 10px; border-bottom: 1px solid #e2e8f0; text-align: left; }
    th { background: #eef4f8; color: #334b65; font-size: 11px; font-weight: 900; }
    td { color: #1f3854; font-size: 12px; font-weight: 800; }
    td:not(:first-child), th:not(:first-child) { text-align: right; }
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
  private readonly subscriptions = new Subscription();

  hotels: RateInventoryLookup[] = [];
  hotelId = '';
  dashboardType: DashboardType = 'front-desk';
  businessDate = today();
  fromDate = firstDayOfMonth();
  toDate = today();
  groupBy = 'day';
  loading = false;
  errorMessage = '';
  dashboard: DashboardResponse = null;

  get title() {
    return ({
      'front-desk': 'Front Desk Dashboard',
      management: 'Management Dashboard',
      revenue: 'Revenue Dashboard',
      housekeeping: 'Housekeeping Dashboard',
      maintenance: 'Maintenance Dashboard',
    })[this.dashboardType];
  }

  get dashboardTypeLabel() {
    return this.dashboardType === 'front-desk' ? 'Operational Dashboard' : 'Dashboard';
  }

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.id === this.hotelId)?.name ?? 'Select hotel';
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

  get maxRevenue() {
    return Math.max(...this.revenueTrend.map(item => item.totalRevenue), 0);
  }

  get panelGroups(): { label: string; items: DashboardPanelItem[] }[] {
    if (!this.dashboard || this.dashboardType !== 'front-desk') return [];
    const data = this.dashboard as FrontDeskDashboardResponse;
    return [
      { label: 'Today Arrivals', items: data.arrivals },
      { label: 'Today Departures', items: data.departures },
      { label: 'In-house Guests', items: data.inHouseGuests },
      { label: 'Dirty Rooms', items: data.dirtyRooms },
      { label: 'Pending Payments', items: data.pendingPayments },
      { label: 'Maintenance Alerts', items: data.maintenanceAlerts },
    ];
  }

  ngOnInit() {
    this.subscriptions.add(this.route.paramMap.subscribe(params => {
      this.dashboardType = normalizeDashboardType(params.get('dashboardType'));
      if (this.hotelId) this.load();
    }));
    this.loadHotels();
  }

  ngOnDestroy() {
    this.subscriptions.unsubscribe();
  }

  hotelChanged(hotelId: string) {
    this.hotelId = hotelId || '';
    this.dashboard = null;
    if (this.hotelId) this.load();
  }

  load() {
    if (!this.hotelId) return;
    this.loading = true;
    this.errorMessage = '';
    const next = {
      next: (response: DashboardResponse) => {
        this.dashboard = response;
        this.loading = false;
      },
      error: (error: unknown) => {
        this.errorMessage = apiMessage(error, 'Unable to load dashboard.');
        this.loading = false;
      },
    };

    if (this.dashboardType === 'management') {
      this.api.managementDashboard(this.hotelId, { fromDate: this.fromDate, toDate: this.toDate }).subscribe(next);
    } else if (this.dashboardType === 'revenue') {
      this.api.revenueDashboard(this.hotelId, { fromDate: this.fromDate, toDate: this.toDate, groupBy: this.groupBy }).subscribe(next);
    } else if (this.dashboardType === 'housekeeping') {
      this.api.housekeepingSummary(this.hotelId, { businessDate: this.businessDate }).subscribe(next);
    } else if (this.dashboardType === 'maintenance') {
      this.api.maintenanceSummary(this.hotelId, { businessDate: this.businessDate }).subscribe(next);
    } else {
      this.api.frontDeskDashboard(this.hotelId, { businessDate: this.businessDate }).subscribe(next);
    }
  }

  exportSummary() {
    window.print();
  }

  barWidth(value: number, max: number) {
    if (!max) return 0;
    return Math.max(4, Math.min(100, (value / max) * 100));
  }

  money(value: number | null | undefined) {
    return new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value ?? 0);
  }

  number(value: number | null | undefined) {
    return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 }).format(value ?? 0);
  }

  private loadHotels() {
    this.hotelsApi.listHotels().subscribe({
      next: hotels => {
        this.hotels = hotels;
        this.hotelId = hotels[0]?.id ?? '';
        if (this.hotelId) this.load();
        else this.errorMessage = 'No active hotels are available.';
      },
      error: error => this.errorMessage = apiMessage(error, 'Unable to load hotels.'),
    });
  }
}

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
    { label: 'Arrivals', value: String(summary.arrivals || 0), tone: 'good', reportCode: 'arrival-report' },
    { label: 'Departures', value: String(summary.departures || 0), tone: 'good', reportCode: 'departure-report' },
    { label: 'In-house', value: String(summary.inHouseGuests || 0), tone: 'good', reportCode: 'in-house-guest-report' },
    { label: 'Pending Check-ins', value: String(summary.pendingCheckIns || 0), tone: 'warn', reportCode: 'arrival-report' },
    { label: 'Pending Checkouts', value: String(summary.pendingCheckouts || 0), tone: 'warn', reportCode: 'departure-report' },
    { label: 'Unassigned Rooms', value: String(summary.unassignedRooms || 0), tone: 'bad', reportCode: 'arrival-report' },
    { label: 'Balance Due', value: money(summary.balanceDueAmount || 0), tone: 'money', reportCode: 'balance-due-report' },
    { label: 'No-show Pending', value: String(summary.noShowPending || 0), tone: 'bad', reportCode: 'no-show-report' },
    { label: 'Available Rooms', value: String(summary.availableRooms || 0), tone: 'good', reportCode: 'daily-occupancy-report' },
  ];
}

function managementCards(summary: ManagementDashboardResponse['summary']): KpiCard[] {
  return [
    { label: 'Bookings', value: String(summary.totalBookings || 0), tone: 'good', reportCode: 'booking-report' },
    { label: 'Occupancy', value: `${summary.occupancyPercentage || 0}%`, tone: 'good', reportCode: 'daily-occupancy-report' },
    { label: 'Room Revenue', value: money(summary.roomRevenue || 0), tone: 'money', reportCode: 'invoice-report' },
    { label: 'Extra Revenue', value: money(summary.extraRevenue || 0), tone: 'money', reportCode: 'invoice-report' },
    { label: 'Paid Amount', value: money(summary.paidAmount || 0), tone: 'money', reportCode: 'payment-collection-report' },
    { label: 'Balance', value: money(summary.balanceAmount || 0), tone: 'warn', reportCode: 'balance-due-report' },
    { label: 'Cancellations', value: String(summary.cancelledBookings || 0), tone: 'bad', reportCode: 'cancellation-report' },
    { label: 'No-shows', value: String(summary.noShowBookings || 0), tone: 'bad', reportCode: 'no-show-report' },
    { label: 'ADR', value: money(summary.averageDailyRate || 0), tone: 'money' },
    { label: 'RevPAR', value: money(summary.revenuePerAvailableRoom || 0), tone: 'money' },
  ];
}

function revenueCards(summary: RevenueDashboardResponse['summary']): KpiCard[] {
  return [
    { label: 'Room Revenue', value: money(summary.roomRevenue || 0), tone: 'money', reportCode: 'invoice-report' },
    { label: 'Extra Revenue', value: money(summary.extraRevenue || 0), tone: 'money', reportCode: 'invoice-report' },
    { label: 'Invoice Revenue', value: money(summary.invoiceRevenue || 0), tone: 'money', reportCode: 'invoice-report' },
    { label: 'Tax Amount', value: money(summary.taxAmount || 0), tone: 'money', reportCode: 'tax-report' },
    { label: 'Collections', value: money(summary.paymentCollection || 0), tone: 'good', reportCode: 'payment-collection-report' },
    { label: 'Refunds', value: money(summary.refundAmount || 0), tone: 'warn', reportCode: 'payment-collection-report' },
    { label: 'Outstanding', value: money(summary.outstandingBalance || 0), tone: 'bad', reportCode: 'balance-due-report' },
  ];
}

function housekeepingCards(summary: HousekeepingDashboardSummaryResponse): KpiCard[] {
  return [
    { label: 'Dirty Rooms', value: String(summary.dirtyRooms || 0), tone: 'warn', reportCode: 'housekeeping-task-report' },
    { label: 'In Cleaning', value: String(summary.inCleaningRooms || 0), tone: 'warn', reportCode: 'housekeeping-task-report' },
    { label: 'Clean Rooms', value: String(summary.cleanRooms || 0), tone: 'good' },
    { label: 'Inspected Rooms', value: String(summary.inspectedRooms || 0), tone: 'good' },
    { label: 'Pending Tasks', value: String(summary.pendingTasks || 0), tone: 'warn', reportCode: 'housekeeping-task-report' },
    { label: 'Assigned Tasks', value: String(summary.assignedTasks || 0), tone: 'good', reportCode: 'housekeeping-task-report' },
    { label: 'Completed Tasks', value: String(summary.completedTasks || 0), tone: 'good', reportCode: 'housekeeping-task-report' },
    { label: 'Failed Inspections', value: String(summary.failedInspections || 0), tone: 'bad', reportCode: 'housekeeping-task-report' },
  ];
}

function maintenanceCards(summary: MaintenanceDashboardSummaryResponse): KpiCard[] {
  return [
    { label: 'Open Requests', value: String(summary.openRequests || 0), tone: 'warn', reportCode: 'maintenance-request-report' },
    { label: 'Assigned', value: String(summary.assignedRequests || 0), tone: 'good', reportCode: 'maintenance-request-report' },
    { label: 'In Progress', value: String(summary.inProgressRequests || 0), tone: 'warn', reportCode: 'maintenance-request-report' },
    { label: 'Completed', value: String(summary.completedRequests || 0), tone: 'good', reportCode: 'maintenance-request-report' },
    { label: 'Urgent', value: String(summary.urgentRequests || 0), tone: 'bad', reportCode: 'maintenance-request-report' },
    { label: 'Out of Service', value: String(summary.outOfServiceRooms || 0), tone: 'bad' },
    { label: 'Out of Order', value: String(summary.outOfOrderRooms || 0), tone: 'bad' },
    { label: 'Avg Resolution', value: `${summary.averageResolutionHours || 0}h`, tone: 'good' },
  ];
}

function apiMessage(error: unknown, fallback: string) {
  const response = error as { error?: { message?: string; detail?: string; title?: string } };
  return response.error?.message || response.error?.detail || response.error?.title || fallback;
}
