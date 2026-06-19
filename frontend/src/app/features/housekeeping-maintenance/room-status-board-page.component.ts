import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { HotelPropertyListItem } from '../../core/models/hotel-property.model';
import { HOUSEKEEPING_STATUSES, MAINTENANCE_STATUSES, OCCUPANCY_STATUSES, OPERATIONAL_STATUSES, type RoomStatusBoardRow } from '../../core/models/housekeeping-maintenance.model';
import { HotelPropertyService } from '../../core/services/hotel-property.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { TranslationService } from '../../core/services/translation.service';
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-room-status-board-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, AmenityPagerComponent],
  template: `
    <section class="hm-page">
      <header class="hm-heading">
        <section>
          <p>{{ 'housekeeping.module' | t }}</p>
          <h1>{{ 'housekeeping.board.title' | t }}</h1>
          <span>{{ selectedHotelName }} | {{ 'housekeeping.roomsInCurrentView' | t:{ count: rows.length } }}</span>
        </section>
        <section class="hm-heading-metrics" [attr.aria-label]="'housekeeping.board.metrics' | t">
          <article>
            <span>{{ 'housekeeping.assignable' | t }}</span>
            <strong>{{ assignableRooms }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.occupied' | t }}</span>
            <strong>{{ occupiedRooms }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.blocked' | t }}</span>
            <strong>{{ blockedRooms }}</strong>
          </article>
        </section>
      </header>

      @if (errorMessage) {
        <section class="hm-alert">{{ errorMessage }}</section>
      }

      <section class="hm-toolbar hm-toolbar-actions-only">
        <button class="hm-primary" type="button" (click)="applyFilters()" [disabled]="!hotelId || loading">
          {{ loading ? ('common.searching' | t) : ('common.search' | t) }}
        </button>
      </section>

      <section class="hm-summary">
        @for (card of boardCards; track card.labelKey) {
          <article [ngClass]="card.tone">
            <span>{{ card.labelKey | t }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="hm-board">
        <header>
          <section>
            <h2>{{ 'housekeeping.board.operationalRoomView' | t }}</h2>
            <span>{{ selectedFilterLabel }}</span>
          </section>
          <a [routerLink]="['/admin/housekeeping-maintenance/dashboard']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.dashboard.shortTitle' | t }}</a>
        </header>

        <section class="hm-board-body">
          <section class="hm-table-wrap">
            <table class="hm-status-board-table no-sr-no">
              <thead>
                <tr>
                  <th>{{ 'housekeeping.room' | t }}</th>
                  <th>{{ 'master.roomType' | t }}</th>
                  <th>{{ 'roomMaster.floor' | t }}</th>
                  <th>{{ 'roomMaster.occupancy' | t }}</th>
                  <th>{{ 'roomMaster.housekeeping' | t }}</th>
                  <th>{{ 'roomMaster.maintenance' | t }}</th>
                  <th>{{ 'roomMaster.operational' | t }}</th>
                  <th>{{ 'housekeeping.currentGuest' | t }}</th>
                  <th>{{ 'housekeeping.nextArrival' | t }}</th>
                  <th>{{ 'common.actions' | t }}</th>
                </tr>
              </thead>
              <tbody>
                @for (row of pagedRows; track row.roomId) {
                  <tr>
                    <td><strong class="hm-room-number">{{ row.roomNumber }}</strong></td>
                    <td>{{ row.roomTypeName }}</td>
                    <td>{{ row.floorName || '--' }}</td>
                    <td><span class="hm-pill" [ngClass]="statusClass(row.occupancyStatus)">{{ statusTranslationKey('occupancy', row.occupancyStatus) | t }}</span></td>
                    <td><span class="hm-pill" [ngClass]="statusClass(row.housekeepingStatus)">{{ statusTranslationKey('housekeeping', row.housekeepingStatus) | t }}</span></td>
                    <td><span class="hm-pill" [ngClass]="statusClass(row.maintenanceStatus)">{{ statusTranslationKey('maintenance', row.maintenanceStatus) | t }}</span></td>
                    <td><span class="hm-pill" [ngClass]="statusClass(row.operationalStatus)">{{ statusTranslationKey('operational', row.operationalStatus) | t }}</span></td>
                    <td>{{ row.currentGuest || '--' }}</td>
                    <td>{{ row.nextArrivalDate || '--' }}<span>{{ row.nextArrivalGuest || '' }}</span></td>
                    <td class="hm-actions">
                      <a class="hm-action hm-action-task" [routerLink]="['/admin/housekeeping-maintenance/tasks']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.task' | t }}</a>
                      <a class="hm-action hm-action-request" [routerLink]="['/admin/housekeeping-maintenance/maintenance-requests']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.request' | t }}</a>
                      <a class="hm-action hm-action-block" [routerLink]="['/admin/housekeeping-maintenance/out-of-service']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.block' | t }}</a>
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
                  <span class="hm-pill" [ngClass]="statusClass(row.operationalStatus)">{{ statusTranslationKey('operational', row.operationalStatus) | t }}</span>
                </header>
                <section class="hm-card-status">
                  <span class="hm-pill" [ngClass]="statusClass(row.occupancyStatus)">{{ statusTranslationKey('occupancy', row.occupancyStatus) | t }}</span>
                  <span class="hm-pill" [ngClass]="statusClass(row.housekeepingStatus)">{{ statusTranslationKey('housekeeping', row.housekeepingStatus) | t }}</span>
                  <span class="hm-pill" [ngClass]="statusClass(row.maintenanceStatus)">{{ statusTranslationKey('maintenance', row.maintenanceStatus) | t }}</span>
                </section>
                <section class="hm-card-detail">
                  <span>{{ 'housekeeping.guest' | t }}</span>
                  <strong>{{ row.currentGuest || '--' }}</strong>
                  <span>{{ 'housekeeping.nextArrival' | t }}</span>
                  <strong>{{ row.nextArrivalDate || '--' }} {{ row.nextArrivalGuest || '' }}</strong>
                </section>
                <footer class="hm-actions">
                  <a class="hm-action hm-action-task" [routerLink]="['/admin/housekeeping-maintenance/tasks']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.task' | t }}</a>
                  <a class="hm-action hm-action-request" [routerLink]="['/admin/housekeeping-maintenance/maintenance-requests']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.request' | t }}</a>
                  <a class="hm-action hm-action-block" [routerLink]="['/admin/housekeeping-maintenance/out-of-service']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.block' | t }}</a>
                  <a class="hm-action hm-action-history" [routerLink]="['/admin/housekeeping-maintenance/status-history']" [queryParams]="{ hotelId: hotelId, roomId: row.roomId }">{{ 'housekeeping.history' | t }}</a>
                </footer>
              </article>
            } @empty {
              <section class="hm-empty">{{ loading ? ('housekeeping.loadingRooms' | t) : ('roomMaster.noRoomsFound' | t) }}</section>
            }
          </section>
        </section>

        <footer class="hm-pager-row">
          <app-amenity-pager
            [length]="rows.length"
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
    :host { display: table-cell; width: auto; min-width: 0; min-height: 0; vertical-align: top; background: #eef3f7; }
    .hm-page { display: grid; align-content: start; gap: 14px; width: 100%; min-width: 0; min-height: calc(100vh - 60px); box-sizing: border-box; padding: clamp(10px, 1.6vw, 18px); padding-bottom: 28px; overflow-x: hidden; overflow-y: visible; background: #eef3f7; color: #13263b; font-family: Raleway, Arial, sans-serif; }
    .hm-page > * { min-width: 0; }
    .hm-heading { display: grid; grid-template-columns: minmax(0, 1fr) minmax(300px, 520px); gap: 14px; align-items: stretch; min-width: 0; padding: 16px; border: 1px solid #c8d3df; background: #fff; }
    .hm-heading p, .hm-heading h1 { margin: 0; }
    .hm-heading p { color: #3a6f84; font-size: 12px; font-weight: 900; text-transform: uppercase; }
    .hm-heading h1 { margin-top: 4px; color: #0b2b4c; font-size: 24px; line-height: 1.2; }
    .hm-heading > section:first-child > span { display: inline-block; margin-top: 7px; color: #5c6f85; font-size: 13px; font-weight: 800; }
    .hm-heading-metrics { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 10px; min-width: 0; }
    .hm-heading-metrics article, .hm-summary article { display: grid; align-content: space-between; min-height: 82px; padding: 13px; border: 1px solid #cbd6e2; background: #f9fbfd; }
    .hm-heading-metrics span, .hm-summary span { color: #61728a; font-size: 12px; font-weight: 900; }
    .hm-heading-metrics strong, .hm-summary strong { color: #09223d; font-size: 26px; line-height: 1; }
    .hm-toolbar { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 10px; align-items: end; min-width: 0; padding: 12px; border: 1px solid #c8d3df; background: #fff; }
    .hm-toolbar-actions-only { grid-template-columns: auto; justify-content: end; }
    .hm-toolbar-actions-only .hm-primary { width: auto; min-width: 140px; }
    label { display: grid; min-width: 0; gap: 5px; color: #435872; font-size: 12px; font-weight: 900; }
    input, select { width: 100%; min-width: 0; height: 38px; box-sizing: border-box; border: 1px solid #b9c7d6; background: #fff; color: #10243a; padding: 0 10px; font: inherit; }
    input:focus, select:focus { outline: 2px solid #95c3d5; outline-offset: 1px; }
    button, a { min-height: 34px; box-sizing: border-box; border: 1px solid #8fa1b6; background: #fff; color: #102d4e; padding: 7px 10px; font-weight: 900; text-align: center; text-decoration: none; white-space: nowrap; }
    .hm-primary { width: 100%; height: 38px; border-color: #0c4a6e; background: #0c4a6e; color: #fff; }
    button:not(:disabled):hover, a:hover { border-color: #0c4a6e; background: #e8f4f8; }
    .hm-primary:not(:disabled):hover { background: #083b58; color: #fff; }
    button:disabled { opacity: .45; cursor: not-allowed; }
    .hm-alert { padding: 12px 14px; border: 1px solid #e4a8a8; background: #fff5f5; color: #8a2626; font-weight: 900; }
    .hm-summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(135px, 1fr)); gap: 10px; min-width: 0; }
    .hm-summary article { min-height: 84px; border-top: 4px solid #64748b; }
    .hm-summary .ready { border-top-color: #15803d; }
    .hm-summary .occupied { border-top-color: #0284c7; }
    .hm-summary .attention { border-top-color: #d97706; }
    .hm-summary .blocked { border-top-color: #b91c1c; }
    .hm-summary .inactive { border-top-color: #7c3aed; }
    .hm-summary .total { border-top-color: #475569; }
    .hm-board { display: grid; grid-template-rows: auto auto auto; min-width: 0; min-height: 0; overflow: visible; border: 1px solid #c8d3df; background: #fff; }
    .hm-board > header { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 13px 14px; border-bottom: 1px solid #d9e2ec; background: #f8fafc; }
    .hm-board h2 { margin: 0; color: #173654; font-size: 16px; }
    .hm-board header span { color: #64748b; font-size: 12px; font-weight: 800; }
    .hm-board > header a { min-width: 112px; }
    .hm-board-body { min-width: 0; background: #fff; }
    .hm-table-wrap { width: 100%; max-width: 100%; overflow-x: auto; overflow-y: visible; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .hm-table-wrap::-webkit-scrollbar { height: 10px; }
    .hm-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .hm-pager-row { display: block; min-width: 0; border-top: 1px solid #d9e2ec; background: #f8fafc; }
    .hm-pager-row app-amenity-pager { display: block; min-width: 0; }
    table { width: 100%; min-width: max(1360px, 100%); border-collapse: collapse; }
    .hm-status-board-table th:last-child, .hm-status-board-table td.hm-actions { width: 330px; min-width: 330px; }
    .hm-status-board-table th:nth-child(1), .hm-status-board-table td:nth-child(1) { width: 88px; }
    .hm-status-board-table th:nth-child(4), .hm-status-board-table td:nth-child(4),
    .hm-status-board-table th:nth-child(5), .hm-status-board-table td:nth-child(5),
    .hm-status-board-table th:nth-child(6), .hm-status-board-table td:nth-child(6),
    .hm-status-board-table th:nth-child(7), .hm-status-board-table td:nth-child(7) { width: 136px; }
    th, td { padding: 11px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: middle; }
    tbody tr { height: 48px; }
    th { position: sticky; top: 0; z-index: 1; background: #eef3f8; color: #425670; font-size: 12px; font-weight: 900; }
    tbody tr:hover { background: #f8fbfd; }
    td span { display: block; color: #64748b; font-size: 12px; }
    .hm-room-number { color: #082b4f; font-size: 14px; }
    .hm-pill { display: inline-flex; align-items: center; justify-content: center; min-width: 82px; min-height: 24px; padding: 3px 8px; border: 1px solid #cbd5e1; background: #f8fafc; color: #102033; font-size: 12px; font-weight: 900; }
    .hm-pill.clean, .hm-pill.inspected, .hm-pill.none, .hm-pill.vacant, .hm-pill.active { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-pill.dirty, .hm-pill.incleaning, .hm-pill.undermaintenance, .hm-pill.reserved, .hm-pill.duein, .hm-pill.dueout { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-pill.occupied, .hm-pill.checkedout, .hm-pill.outofservice, .hm-pill.outoforder, .hm-pill.inactive, .hm-pill.blocked { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-actions { display: grid; grid-template-columns: repeat(4, minmax(72px, 1fr)); gap: 6px; }
    .hm-actions a { width: 100%; min-height: 31px; padding: 6px 7px; overflow: hidden; text-overflow: ellipsis; }
    .hm-empty { padding: 24px; color: #64748b; text-align: center; font-weight: 900; }
    .hm-room-cards { display: none; }
    @media (max-width: 1500px) {
      .hm-heading { grid-template-columns: 1fr; }
    }
    @media (max-width: 991px) {
      :host { display: block; }
      .hm-page { min-height: calc(100vh - 60px); }
    }
    @media (max-width: 900px) {
      .hm-toolbar { grid-template-columns: 1fr 1fr; }
      .hm-summary { grid-template-columns: 1fr 1fr; }
      .hm-table-wrap { display: none; }
      .hm-room-cards { display: grid; gap: 10px; padding: 12px; padding-bottom: 20px; }
      .hm-room-card { display: grid; gap: 11px; padding: 12px; border: 1px solid #d4dee9; background: #fff; }
      .hm-room-card header { display: flex; justify-content: space-between; gap: 10px; align-items: flex-start; padding: 0; border: 0; background: transparent; }
      .hm-room-card strong { color: #082b4f; font-size: 18px; }
      .hm-room-card header span:not(.hm-pill) { display: block; margin-top: 3px; color: #66788d; font-size: 12px; font-weight: 800; }
      .hm-card-status { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
      .hm-card-detail { display: grid; grid-template-columns: auto 1fr; gap: 4px 10px; align-items: baseline; }
      .hm-card-detail span { color: #64748b; font-size: 11px; font-weight: 900; text-transform: uppercase; }
      .hm-card-detail strong { color: #173654; font-size: 12px; }
    }
    @media (max-width: 560px) {
      .hm-page { padding: 8px; padding-bottom: 70px; }
      .hm-heading, .hm-toolbar { padding: 12px; }
      .hm-heading h1 { font-size: 20px; }
      .hm-heading-metrics, .hm-toolbar, .hm-summary { grid-template-columns: 1fr; }
      .hm-toolbar-actions-only { justify-content: stretch; }
      .hm-board > header { align-items: stretch; flex-direction: column; }
      .hm-actions { grid-template-columns: 1fr 1fr; }
      .hm-card-detail { grid-template-columns: 1fr; }
    }
  `],
})
export class RoomStatusBoardPageComponent implements OnInit, OnDestroy {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly service = inject(HousekeepingMaintenanceService);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  readonly operationalStatuses = OPERATIONAL_STATUSES;
  hotels: HotelPropertyListItem[] = [];
  hotelId = '';
  occupancyStatus = '';
  housekeepingStatus = '';
  maintenanceStatus = '';
  operationalStatus = '';
  loading = false;
  errorMessage = '';
  rows: RoomStatusBoardRow[] = [];
  page = 1;
  pageSize = 20;

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? this.t('master.selectHotel', 'Select Hotel');
  }

  get assignableRooms() {
    return this.rows.filter(row =>
      row.occupancyStatus === 'Vacant' &&
      ['Clean', 'Inspected'].includes(row.housekeepingStatus) &&
      row.maintenanceStatus === 'None' &&
      row.operationalStatus === 'Active'
    ).length;
  }

  get occupiedRooms() {
    return this.rows.filter(row => row.occupancyStatus === 'Occupied').length;
  }

  get blockedRooms() {
    return this.rows.filter(row => ['OutOfService', 'OutOfOrder', 'UnderMaintenance'].includes(row.maintenanceStatus)).length;
  }

  get cleaningAttentionRooms() {
    return this.rows.filter(row => ['Dirty', 'InCleaning', 'Blocked'].includes(row.housekeepingStatus)).length;
  }

  get inactiveRooms() {
    return this.rows.filter(row => row.operationalStatus === 'Inactive').length;
  }

  get boardCards() {
    return [
      { labelKey: 'housekeeping.totalRooms', value: this.rows.length, tone: 'total' },
      { labelKey: 'housekeeping.assignable', value: this.assignableRooms, tone: 'ready' },
      { labelKey: 'housekeeping.occupied', value: this.occupiedRooms, tone: 'occupied' },
      { labelKey: 'housekeeping.cleaningAttention', value: this.cleaningAttentionRooms, tone: 'attention' },
      { labelKey: 'housekeeping.maintenanceBlocked', value: this.blockedRooms, tone: 'blocked' },
      { labelKey: 'roomStatus.operational.Inactive', value: this.inactiveRooms, tone: 'inactive' },
    ];
  }

  get pageCount() {
    return Math.max(1, Math.ceil(this.rows.length / this.pageSize));
  }

  get pageIndex() {
    return Math.min(this.page, this.pageCount) - 1;
  }

  get pagedRows() {
    const start = this.pageIndex * this.pageSize;
    return this.rows.slice(start, start + this.pageSize);
  }

  get selectedFilterLabel() {
    const filters = [
      this.occupancyStatus && `${this.t('roomMaster.occupancy', 'Occupancy')}: ${this.statusLabel('occupancy', this.occupancyStatus)}`,
      this.housekeepingStatus && `${this.t('roomMaster.housekeeping', 'Housekeeping')}: ${this.statusLabel('housekeeping', this.housekeepingStatus)}`,
      this.maintenanceStatus && `${this.t('roomMaster.maintenance', 'Maintenance')}: ${this.statusLabel('maintenance', this.maintenanceStatus)}`,
      this.operationalStatus && `${this.t('roomMaster.operational', 'Operational')}: ${this.statusLabel('operational', this.operationalStatus)}`,
    ].filter(Boolean);
    return filters.length ? filters.join(' | ') : this.t('housekeeping.allStatuses', 'All statuses');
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

  private loadHotels() {
    this.hotelsApi.listHotels({ page: 1, size: 500, status: 'Active', sort: 'hotelName:asc' }).subscribe({
      next: response => {
        this.hotels = response.items ?? [];
        if (!this.hotelId && this.hotels.length > 0) {
          this.hotelId = this.hotels.find(hotel => hotel.isDefaultHotel)?.hotelId ?? this.hotels[0].hotelId;
          this.registerShellFilters();
          this.load();
        } else {
          this.registerShellFilters();
        }
      },
      error: () => {
        this.errorMessage = this.t('housekeeping.error.loadHotels', 'Unable to load hotels.');
      },
    });
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      return;
    }
    this.loading = true;
    this.errorMessage = '';
    this.service.roomStatusBoard(this.hotelId, {
      occupancyStatus: this.occupancyStatus,
      housekeepingStatus: this.housekeepingStatus,
      maintenanceStatus: this.maintenanceStatus,
      operationalStatus: this.operationalStatus,
    }).subscribe({
      next: response => { this.rows = response.items ?? []; this.loading = false; },
      error: () => { this.errorMessage = this.t('housekeeping.error.loadBoard', 'Unable to load room status board.'); this.loading = false; },
    });
  }

  statusClass(status: string) {
    return status.toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  statusTranslationKey(group: string, status: string) {
    return `roomStatus.${group}.${status}`;
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
  }

  private statusLabel(group: string, status: string) {
    return this.t(this.statusTranslationKey(group, status), status.replace(/([a-z])([A-Z])/g, '$1 $2'));
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private resetPagination() {
    this.page = 1;
  }

  private registerShellFilters(): void {
    const config = this.boardShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private boardShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'housekeeping-room-status-board',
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
          id: 'operationalStatus',
          label: this.t('roomMaster.operational', 'Operational'),
          type: 'select',
          options: this.statusOptions('operational', this.operationalStatuses),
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
      occupancyStatus: this.occupancyStatus,
      housekeepingStatus: this.housekeepingStatus,
      maintenanceStatus: this.maintenanceStatus,
      operationalStatus: this.operationalStatus,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    this.hotelId = values['hotelId'] || '';
    this.occupancyStatus = values['occupancyStatus'] || '';
    this.housekeepingStatus = values['housekeepingStatus'] || '';
    this.maintenanceStatus = values['maintenanceStatus'] || '';
    this.operationalStatus = values['operationalStatus'] || '';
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
      ...statuses.map(status => ({ label: this.statusLabel(group, status), value: status })),
    ];
  }
}
