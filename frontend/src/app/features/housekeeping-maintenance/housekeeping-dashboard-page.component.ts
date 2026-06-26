import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { HotelPropertyListItem } from '../../core/models/hotel-property.model';
import {
  HOUSEKEEPING_STATUSES,
  MAINTENANCE_STATUSES,
  OCCUPANCY_STATUSES,
  type HousekeepingDashboardRoom,
  type HousekeepingDashboardSummary,
} from '../../core/models/housekeeping-maintenance.model';
import { HotelPropertyService } from '../../core/services/hotel-property.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-housekeeping-dashboard-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, PmsScreenLoaderComponent, TranslatePipe, AmenityPagerComponent],
  template: `
    <section class="hm-page">
      <header class="hm-heading">
        <section>
          <p>{{ 'housekeeping.module' | t }}</p>
          <h1>{{ 'housekeeping.dashboard.title' | t }}</h1>
          <span>{{ selectedHotelName }} | {{ date || ('housekeeping.today' | t) }}</span>
        </section>
        <section class="hm-heading-metrics" [attr.aria-label]="'housekeeping.dashboard.roomMetrics' | t">
          <article>
            <span>{{ 'housekeeping.totalRooms' | t }}</span>
            <strong>{{ rows.length }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.ready' | t }}</span>
            <strong>{{ readyRooms }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.attention' | t }}</span>
            <strong>{{ attentionRooms }}</strong>
          </article>
        </section>
      </header>

      @if (errorMessage) {
        <section class="hm-alert">{{ errorMessage }}</section>
      }

      @if (loading) {
        <app-pms-screen-loader
          [message]="'common.loading' | t"
          [subtext]="dashboardLoadingSubtext()">
        </app-pms-screen-loader>
      }

      <section class="hm-toolbar hm-toolbar-actions-only">
        <button class="hm-primary" type="button" (click)="applyFilters()" [disabled]="!hotelId || loading">
          {{ loading ? ('common.refreshing' | t) : ('common.refresh' | t) }}
        </button>
      </section>

      <section class="hm-summary">
        @for (card of summaryCards; track card.labelKey) {
          <article class="hm-summary-card" [ngClass]="card.tone">
            <span>{{ card.labelKey | t }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="hm-board">
        <header>
          <section>
            <h2>{{ 'housekeeping.dashboard.liveRoomStatus' | t }}</h2>
            <span>{{ 'housekeeping.roomsInCurrentView' | t:{ count: displayRows.length } }}</span>
          </section>
          <a [routerLink]="['/admin/housekeeping-maintenance/room-status-board']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.openBoard' | t }}</a>
        </header>

        <section class="hm-table-wrap">
          <table class="hm-dashboard-table no-sr-no">
            <thead>
              <tr>
                <th>{{ 'housekeeping.room' | t }}</th>
                <th>{{ 'housekeeping.type' | t }}</th>
                <th>{{ 'roomMaster.floor' | t }}</th>
                <th>{{ 'roomMaster.occupancy' | t }}</th>
                <th>{{ 'roomMaster.housekeeping' | t }}</th>
                <th>{{ 'roomMaster.maintenance' | t }}</th>
                <th>{{ 'housekeeping.assigned' | t }}</th>
                <th>{{ 'housekeeping.task' | t }}</th>
                <th>{{ 'housekeeping.updated' | t }}</th>
                <th>{{ 'common.actions' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (row of pagedRows; track row.roomId) {
                <tr [ngClass]="roomRowClass(row)">
                  <td><strong class="hm-room-number">{{ row.roomNumber }}</strong></td>
                  <td>{{ row.roomTypeName }}</td>
                  <td>{{ row.floorName || '--' }}</td>
                  <td><span class="hm-pill" [ngClass]="statusClass('occupancy', row.occupancyStatus)">{{ statusTranslationKey('occupancy', row.occupancyStatus) | t }}</span></td>
                  <td><span class="hm-pill" [ngClass]="statusClass('housekeeping', row.housekeepingStatus)">{{ statusTranslationKey('housekeeping', row.housekeepingStatus) | t }}</span></td>
                  <td><span class="hm-pill" [ngClass]="statusClass('maintenance', row.maintenanceStatus)">{{ statusTranslationKey('maintenance', row.maintenanceStatus) | t }}</span></td>
                  <td>{{ row.assignedStaffName || '--' }}</td>
                  <td>{{ row.currentTaskStatus ? (taskStatusTranslationKey(row.currentTaskStatus) | t) : '--' }}</td>
                  <td>{{ row.lastUpdatedOnUtc | date: 'short' }}</td>
                  <td class="hm-actions">
                    @if (row.currentTaskId && row.actions.canStartCleaning) {
                      <button class="hm-action hm-action-start" type="button" (click)="start(row)">{{ 'common.start' | t }}</button>
                    }
                    @if (row.currentTaskId && row.actions.canMarkClean) {
                      <button class="hm-action hm-action-clean" type="button" (click)="complete(row)">{{ 'housekeeping.clean' | t }}</button>
                    }
                    @if (row.currentTaskId && row.actions.canInspect) {
                      <button class="hm-action hm-action-inspect" type="button" (click)="inspect(row)">{{ 'housekeeping.inspect' | t }}</button>
                    }
                    <a class="hm-action hm-action-history" [routerLink]="['/admin/housekeeping-maintenance/status-history']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.history' | t }}</a>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="10" class="hm-empty">{{ loading ? ('housekeeping.loadingRooms' | t) : ('roomMaster.noRoomsFound' | t) }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <section class="hm-room-cards">
          @for (row of pagedRows; track row.roomId) {
            <article class="hm-room-card">
              <header>
                <section>
                  <strong>{{ row.roomNumber }}</strong>
                  <span>{{ row.roomTypeName }} | {{ row.floorName || ('housekeeping.noFloor' | t) }}</span>
                </section>
                <span class="hm-pill" [ngClass]="statusClass('housekeeping', row.housekeepingStatus)">{{ statusTranslationKey('housekeeping', row.housekeepingStatus) | t }}</span>
              </header>
              <section class="hm-card-status">
                <span class="hm-pill" [ngClass]="statusClass('occupancy', row.occupancyStatus)">{{ statusTranslationKey('occupancy', row.occupancyStatus) | t }}</span>
                <span class="hm-pill" [ngClass]="statusClass('maintenance', row.maintenanceStatus)">{{ statusTranslationKey('maintenance', row.maintenanceStatus) | t }}</span>
                <span>{{ row.currentTaskStatus ? (taskStatusTranslationKey(row.currentTaskStatus) | t) : ('housekeeping.noTask' | t) }}</span>
              </section>
              <footer class="hm-actions">
                @if (row.currentTaskId && row.actions.canStartCleaning) {
                  <button class="hm-action hm-action-start" type="button" (click)="start(row)">{{ 'common.start' | t }}</button>
                }
                @if (row.currentTaskId && row.actions.canMarkClean) {
                  <button class="hm-action hm-action-clean" type="button" (click)="complete(row)">{{ 'housekeeping.clean' | t }}</button>
                }
                @if (row.currentTaskId && row.actions.canInspect) {
                  <button class="hm-action hm-action-inspect" type="button" (click)="inspect(row)">{{ 'housekeeping.inspect' | t }}</button>
                }
                <a class="hm-action hm-action-history" [routerLink]="['/admin/housekeeping-maintenance/status-history']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.history' | t }}</a>
              </footer>
            </article>
          } @empty {
            <section class="hm-empty">{{ loading ? ('housekeeping.loadingRooms' | t) : ('roomMaster.noRoomsFound' | t) }}</section>
          }
        </section>

        <footer class="hm-pager-row">
          <app-amenity-pager
            [length]="displayRows.length"
            [pageIndex]="pageIndex"
            [pageSize]="pageSize"
            [pageSizeOptions]="[20, 50, 100]"
            [enableExport]="false"
            [enableDomSorting]="false"
            [enableSerialNumber]="false"
            (page)="changePage($event)"
          />
        </footer>
      </section>
    </section>
  `,
  styles: [`
    :host { display: table-cell; width: auto; height: calc(100vh - var(--erp-topbar-height, 44px)); min-width: 0; min-height: 0; vertical-align: top; background: #eef3f7; }
    .hm-page { position: relative; display: grid; align-content: start; gap: 14px; width: 100%; height: calc(100vh - var(--erp-topbar-height, 44px)); min-width: 0; min-height: 0; box-sizing: border-box; padding: 0 clamp(10px, 1.6vw, 18px) clamp(110px, 12vh, 150px); overflow-x: hidden; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #91a5b9 #e6edf4; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #eef3f7; color: #13263b; font-family: Raleway, Arial, sans-serif; }
    .hm-page > * { min-width: 0; }
    .hm-page::-webkit-scrollbar { width: 11px; height: 11px; }
    .hm-page::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-page::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .hm-page::-webkit-scrollbar-thumb:hover { background: #6f849a; }
    .hm-heading { display: grid; grid-template-columns: minmax(0, 1fr) minmax(280px, 520px); gap: 14px; align-items: stretch; min-width: 0; padding: 16px; border: 1px solid #c8d3df; background: #fff; }
    .hm-heading p, .hm-heading h1 { margin: 0; }
    .hm-heading p { color: #3a6f84; font-size: 12px; font-weight: 800; text-transform: uppercase; }
    .hm-heading h1 { margin-top: 4px; color: #0b2b4c; font-size: 24px; line-height: 1.2; }
    .hm-heading > section:first-child > span { display: inline-block; margin-top: 7px; color: #5c6f85; font-size: 13px; font-weight: 700; }
    .hm-heading-metrics { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 10px; min-width: 0; }
    .hm-heading-metrics article, .hm-summary-card { position: relative; display: grid; align-content: space-between; min-height: 82px; padding: 13px; border: 1px solid #cbd6e2; background: #f9fbfd; }
    .hm-heading-metrics span, .hm-summary-card span { color: #61728a; font-size: 12px; font-weight: 800; }
    .hm-heading-metrics strong, .hm-summary-card strong { color: #09223d; font-size: 26px; line-height: 1; }
    .hm-toolbar { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 10px; align-items: end; min-width: 0; padding: 12px; border: 1px solid #c8d3df; background: #fff; }
    .hm-toolbar-actions-only { grid-template-columns: auto; justify-content: end; }
    .hm-toolbar-actions-only .hm-primary { width: auto; min-width: 140px; }
    label { display: grid; min-width: 0; gap: 5px; color: #435872; font-size: 12px; font-weight: 800; }
    input, select { width: 100%; min-width: 0; height: 38px; box-sizing: border-box; border: 1px solid #b9c7d6; background: #fff; color: #10243a; padding: 0 10px; font: inherit; }
    input:focus, select:focus { outline: 2px solid #95c3d5; outline-offset: 1px; }
    button, a { min-height: 34px; box-sizing: border-box; border: 1px solid #8fa1b6; background: #fff; color: #102d4e; padding: 7px 10px; font-weight: 800; text-align: center; text-decoration: none; white-space: nowrap; }
    .hm-primary { width: 100%; height: 38px; border-color: #0c4a6e; background: #0c4a6e; color: #fff; }
    button:not(:disabled):hover, a:hover { border-color: #0c4a6e; background: #e8f4f8; }
    .hm-primary:not(:disabled):hover { background: #083b58; color: #fff; }
    button:disabled { opacity: .45; cursor: not-allowed; }
    .hm-alert { padding: 12px 14px; border: 1px solid #e4a8a8; background: #fff5f5; color: #8a2626; font-weight: 800; }
    .hm-summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(135px, 1fr)); gap: 10px; min-width: 0; }
    .hm-summary-card { min-height: 94px; border-top: 4px solid #7e8da1; }
    .hm-summary-card.warn { border-top-color: #d97706; }
    .hm-summary-card.active { border-top-color: #0284c7; }
    .hm-summary-card.ready { border-top-color: #15803d; }
    .hm-summary-card.neutral { border-top-color: #64748b; }
    .hm-summary-card.blocked { border-top-color: #b91c1c; }
    .hm-board { min-width: 0; border: 1px solid #c8d3df; background: #fff; }
    .hm-board > header { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 13px 14px; border-bottom: 1px solid #d9e2ec; background: #f8fafc; }
    .hm-board h2 { margin: 0; color: #173654; font-size: 16px; }
    .hm-board header span { color: #64748b; font-size: 12px; font-weight: 700; }
    .hm-board > header a { min-width: 112px; }
    .hm-table-wrap { width: 100%; max-width: 100%; overflow-x: auto; overflow-y: hidden; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .hm-table-wrap::-webkit-scrollbar { height: 10px; }
    .hm-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    table { width: 100%; border-collapse: collapse; min-width: max(1320px, 100%); }
    .hm-dashboard-table th:last-child, .hm-dashboard-table td.hm-actions { width: 316px; min-width: 316px; }
    .hm-dashboard-table th:nth-child(1), .hm-dashboard-table td:nth-child(1) { width: 88px; }
    .hm-dashboard-table th:nth-child(4), .hm-dashboard-table td:nth-child(4),
    .hm-dashboard-table th:nth-child(5), .hm-dashboard-table td:nth-child(5),
    .hm-dashboard-table th:nth-child(6), .hm-dashboard-table td:nth-child(6) { width: 136px; }
    th, td { padding: 11px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: middle; }
    th { position: sticky; top: 0; z-index: 1; background: #eef3f8; color: #425670; font-size: 12px; font-weight: 900; }
    tbody tr:hover { background: #f8fbfd; }
    .hm-room-number { color: #082b4f; font-size: 14px; }
    .hm-pill { display: inline-flex; align-items: center; justify-content: center; min-width: 78px; min-height: 24px; padding: 3px 8px; border: 1px solid #cbd5e1; background: #f8fafc; color: #102033; font-size: 12px; font-weight: 800; }
    .hm-pill.clean, .hm-pill.inspected, .hm-pill.none, .hm-pill.vacant, .hm-pill.active { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-pill.dirty, .hm-pill.incleaning, .hm-pill.undermaintenance { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-pill.occupied, .hm-pill.outofservice, .hm-pill.outoforder, .hm-pill.inactive { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-actions { display: grid; grid-template-columns: repeat(4, minmax(68px, 1fr)); gap: 6px; }
    .hm-actions button, .hm-actions a { width: 100%; min-height: 31px; padding: 6px 7px; overflow: hidden; text-overflow: ellipsis; }
    .hm-empty { padding: 24px; color: #64748b; text-align: center; font-weight: 800; }
    .hm-room-cards { display: none; }
    @media (max-width: 1500px) {
      .hm-heading { grid-template-columns: 1fr; }
    }
    @media (max-width: 991px) {
      :host { display: block; height: auto; }
      .hm-page { height: auto; min-height: calc(100vh - var(--erp-topbar-height, 44px)); overflow: visible; }
    }
    @media (max-width: 900px) {
      .hm-toolbar { grid-template-columns: 1fr 1fr; }
      .hm-summary { grid-template-columns: 1fr 1fr; }
      .hm-table-wrap { display: none; }
      .hm-room-cards { display: grid; gap: 10px; padding: 12px; }
      .hm-room-card { display: grid; gap: 11px; padding: 12px; border: 1px solid #d4dee9; background: #fff; }
      .hm-room-card header { display: flex; justify-content: space-between; gap: 10px; align-items: flex-start; padding: 0; border: 0; background: transparent; }
      .hm-room-card strong { color: #082b4f; font-size: 18px; }
      .hm-room-card header span:not(.hm-pill) { display: block; margin-top: 3px; color: #66788d; font-size: 12px; font-weight: 700; }
      .hm-card-status { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
      .hm-card-status > span:last-child { color: #64748b; font-size: 12px; font-weight: 800; }
    }
    @media (max-width: 560px) {
      .hm-page { padding: 8px; padding-bottom: 70px; }
      .hm-heading, .hm-toolbar { padding: 12px; }
      .hm-heading h1 { font-size: 20px; }
      .hm-heading-metrics, .hm-toolbar, .hm-summary { grid-template-columns: 1fr; }
      .hm-toolbar-actions-only { justify-content: stretch; }
      .hm-board > header { align-items: stretch; flex-direction: column; }
      .hm-actions { grid-template-columns: 1fr 1fr; }
    }
  `],
})
export class HousekeepingDashboardPageComponent implements OnInit, OnDestroy {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly service = inject(HousekeepingMaintenanceService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  hotels: HotelPropertyListItem[] = [];
  hotelId = '';
  date = new Date().toISOString().slice(0, 10);
  occupancyStatus = '';
  housekeepingStatus = '';
  maintenanceStatus = '';
  loading = false;
  errorMessage = '';
  summary: Partial<HousekeepingDashboardSummary> = {};
  rows: HousekeepingDashboardRoom[] = [];
  page = 1;
  pageSize = 20;
  quickFilter: 'all' | 'needsCleaning' | 'ready' | 'occupied' | 'maintenance' = 'all';
  readonly quickFilters = [
    { value: 'all' as const, label: 'All' },
    { value: 'needsCleaning' as const, label: 'Needs Cleaning' },
    { value: 'ready' as const, label: 'Ready' },
    { value: 'occupied' as const, label: 'Occupied' },
    { value: 'maintenance' as const, label: 'Maintenance' },
  ];

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? this.t('master.selectHotel', 'Select Hotel');
  }

  get readyRooms() {
    return (this.summary.cleanRooms || 0) + (this.summary.inspectedRooms || 0);
  }

  get attentionRooms() {
    return (this.summary.dirtyRooms || 0) +
      (this.summary.inCleaningRooms || 0) +
      (this.summary.outOfServiceRooms || 0) +
      (this.summary.outOfOrderRooms || 0) +
      (this.summary.pendingCleaningTasks || 0);
  }

  get summaryCards() {
    return [
      { labelKey: 'housekeeping.dirtyRooms', value: this.summary.dirtyRooms || 0, tone: 'warn' },
      { labelKey: 'housekeeping.inCleaning', value: this.summary.inCleaningRooms || 0, tone: 'active' },
      { labelKey: 'housekeeping.cleanRooms', value: this.summary.cleanRooms || 0, tone: 'ready' },
      { labelKey: 'housekeeping.inspectedRooms', value: this.summary.inspectedRooms || 0, tone: 'ready' },
      { labelKey: 'housekeeping.occupiedRooms', value: this.summary.occupiedRooms || 0, tone: 'neutral' },
      { labelKey: 'housekeeping.outOfService', value: this.summary.outOfServiceRooms || 0, tone: 'blocked' },
      { labelKey: 'housekeeping.outOfOrder', value: this.summary.outOfOrderRooms || 0, tone: 'blocked' },
      { labelKey: 'housekeeping.pendingTasks', value: this.summary.pendingCleaningTasks || 0, tone: 'warn' },
    ];
  }

  get pageCount() {
    return Math.max(1, Math.ceil(this.displayRows.length / this.pageSize));
  }

  get pageIndex() {
    return Math.min(this.page, this.pageCount) - 1;
  }

  get pagedRows() {
    const start = this.pageIndex * this.pageSize;
    return this.displayRows.slice(start, start + this.pageSize);
  }

  get displayRows() {
    if (this.quickFilter === 'needsCleaning') {
      return this.rows.filter(row => ['Dirty', 'InCleaning'].includes(row.housekeepingStatus));
    }
    if (this.quickFilter === 'ready') {
      return this.rows.filter(row =>
        row.occupancyStatus === 'Vacant' &&
        ['Clean', 'Inspected'].includes(row.housekeepingStatus) &&
        row.maintenanceStatus === 'None' &&
        row.operationalStatus === 'Active'
      );
    }
    if (this.quickFilter === 'occupied') {
      return this.rows.filter(row => row.occupancyStatus === 'Occupied');
    }
    if (this.quickFilter === 'maintenance') {
      return this.rows.filter(row => ['UnderMaintenance', 'OutOfService', 'OutOfOrder'].includes(row.maintenanceStatus));
    }
    return this.rows;
  }

  ngOnInit() {
    this.registerShellFilters();
    this.loadHotels();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.resetPagination();
    this.registerShellFilters();
    if (hotelId) this.load();
  }

  applyFilters() {
    this.resetPagination();
    this.registerShellFilters();
    this.load();
  }

  applyQuickFilter(filter: typeof this.quickFilter) {
    this.quickFilter = filter;
    this.resetPagination();
    this.registerShellFilters();
  }

  private loadHotels() {
    this.loading = true;
    this.errorMessage = '';
    this.hotelsApi.listHotels({ page: 1, size: 500, status: 'Active', sort: 'hotelName:asc' }).subscribe({
      next: response => {
        this.hotels = response.items ?? [];
        if (!this.hotelId && this.hotels.length > 0) {
          this.hotelId = this.hotels.find(hotel => hotel.isDefaultHotel)?.hotelId ?? this.hotels[0].hotelId;
          this.registerShellFilters();
          this.load();
        } else {
          this.registerShellFilters();
          this.loading = false;
        }
      },
      error: () => {
        this.errorMessage = this.t('housekeeping.error.loadHotels', 'Unable to load hotels.');
        this.loading = false;
      },
    });
  }

  load() {
    if (!this.hotelId) {
      this.summary = {};
      this.rows = [];
      return;
    }
    this.loading = true;
    this.errorMessage = '';
    this.service.dashboard(this.hotelId, {
      date: this.date,
      occupancyStatus: this.occupancyStatus,
      housekeepingStatus: this.housekeepingStatus,
      maintenanceStatus: this.maintenanceStatus,
    }).subscribe({
      next: response => {
        this.summary = response.summary;
        this.rows = response.items ?? [];
        this.loading = false;
      },
      error: () => {
        this.errorMessage = this.t('housekeeping.error.loadDashboard', 'Unable to load housekeeping dashboard.');
        this.loading = false;
      },
    });
  }

  start(row: HousekeepingDashboardRoom) {
    if (!row.currentTaskId) return;
    this.service.startTask(row.currentTaskId).subscribe(() => this.load());
  }

  complete(row: HousekeepingDashboardRoom) {
    if (!row.currentTaskId) return;
    this.service.completeTask(row.currentTaskId).subscribe(() => this.load());
  }

  inspect(row: HousekeepingDashboardRoom) {
    if (!row.currentTaskId) return;
    this.service.inspectTask(row.currentTaskId).subscribe(() => this.load());
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
  }

  statusClass(category: string, status: string) {
    return `${category} ${status.toLowerCase().replace(/[^a-z0-9]/g, '')}`;
  }

  statusTranslationKey(group: string, status: string) {
    return `roomStatus.${group}.${status}`;
  }

  taskStatusTranslationKey(status: string) {
    return `housekeeping.taskStatus.${status}`;
  }

  roomRowClass(row: HousekeepingDashboardRoom) {
    if (['OutOfService', 'OutOfOrder', 'UnderMaintenance'].includes(row.maintenanceStatus)) return 'hm-row-blocked';
    if (row.housekeepingStatus === 'Dirty') return 'hm-row-dirty';
    if (row.housekeepingStatus === 'InCleaning') return 'hm-row-cleaning';
    if (row.occupancyStatus === 'Occupied') return 'hm-row-occupied';
    if (row.occupancyStatus === 'Vacant' && ['Clean', 'Inspected'].includes(row.housekeepingStatus)) return 'hm-row-ready';
    return '';
  }

  dashboardLoadingSubtext() {
    return this.t('housekeeping.dashboard.loadingSubtext', 'Preparing housekeeping dashboard data.');
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private resetPagination() {
    this.page = 1;
  }

  private registerShellFilters(): void {
    const config = this.dashboardShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private dashboardShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'housekeeping-dashboard',
      title: this.t('housekeeping.filtersTitle', 'Housekeeping filters'),
      fields: [
        {
          id: 'hotelId',
          label: this.t('master.hotel', 'Hotel'),
          type: 'select',
          options: this.hotelOptions(),
          width: 'lg',
        },
        {
          id: 'date',
          label: this.t('housekeeping.taskDate', 'Date'),
          type: 'date',
          width: 'sm',
        },
        {
          id: 'occupancyStatus',
          label: this.t('roomMaster.occupancy', 'Occupancy'),
          type: 'select',
          options: this.statusOptions('occupancy', this.occupancyStatuses),
        },
        {
          id: 'housekeepingStatus',
          label: this.t('roomMaster.housekeeping', 'Housekeeping'),
          type: 'select',
          options: this.statusOptions('housekeeping', this.housekeepingStatuses),
        },
        {
          id: 'maintenanceStatus',
          label: this.t('roomMaster.maintenance', 'Maintenance'),
          type: 'select',
          options: this.statusOptions('maintenance', this.maintenanceStatuses),
        },
        {
          id: 'quickFilter',
          label: this.t('housekeeping.quickFilter', 'Quick filter'),
          type: 'select',
          options: this.quickFilterOptions(),
          countAsActive: false,
        },
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId,
      date: this.date,
      occupancyStatus: this.occupancyStatus,
      housekeepingStatus: this.housekeepingStatus,
      maintenanceStatus: this.maintenanceStatus,
      quickFilter: this.quickFilter,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
    this.date = values['date'] || '';
    this.occupancyStatus = values['occupancyStatus'] || '';
    this.housekeepingStatus = values['housekeepingStatus'] || '';
    this.maintenanceStatus = values['maintenanceStatus'] || '';
    this.quickFilter = (values['quickFilter'] as typeof this.quickFilter) || 'all';
    this.resetPagination();
    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.hotelName, value: hotel.hotelId })),
    ];
  }

  private statusOptions(group: string, statuses: readonly string[]): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...statuses.map(status => ({ label: this.t(this.statusTranslationKey(group, status), status), value: status })),
    ];
  }

  private quickFilterOptions(): ShellTopFilterOption[] {
    return this.quickFilters.map(filter => ({ label: filter.label, value: filter.value }));
  }
}
