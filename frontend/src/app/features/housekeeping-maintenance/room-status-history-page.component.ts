import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { HotelPropertyListItem } from '../../core/models/hotel-property.model';
import type { RoomStatusHistory } from '../../core/models/housekeeping-maintenance.model';
import type { RoomMaster } from '../../core/models/room-setup.model';
import { HotelPropertyService } from '../../core/services/hotel-property.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { RoomApiService } from '../../core/services/room-api.service';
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
  selector: 'app-room-status-history-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, AmenityPagerComponent],
  template: `
    <section class="hm-page">
      <header class="hm-heading">
        <section>
          <p>{{ 'housekeeping.module' | t }}</p>
          <h1>{{ 'housekeeping.history.title' | t }}</h1>
          <span>{{ selectedHotelName }} | {{ selectedRoomLabel }}</span>
        </section>
        <section class="hm-heading-metrics" [attr.aria-label]="'housekeeping.history.metrics' | t">
          <article>
            <span>{{ 'housekeeping.changes' | t }}</span>
            <strong>{{ rows.length }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.latestCategory' | t }}</span>
            <strong>{{ latestCategory }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.filteredBy' | t }}</span>
            <strong>{{ statusCategory ? categoryLabel(statusCategory) : ('common.all' | t) }}</strong>
          </article>
        </section>
      </header>

      @if (errorMessage) {
        <section class="hm-alert">{{ errorMessage }}</section>
      }

      <header class="hm-toolbar hm-toolbar-actions-only">
        <button class="hm-primary" type="button" (click)="applyFilters()" [disabled]="!roomId || loading">
          {{ loading ? ('common.searching' | t) : ('common.search' | t) }}
        </button>
      </header>

      <section class="hm-category-strip" [attr.aria-label]="'housekeeping.history.categories' | t">
        @for (card of categoryCards; track card.labelKey) {
          <article [ngClass]="card.tone">
            <span>{{ card.labelKey | t }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="hm-board">
        <header>
          <section>
            <h2>{{ 'housekeeping.history.changeLog' | t }}</h2>
            <span>{{ 'housekeeping.history.changesForRoom' | t:{ count: rows.length, room: selectedRoomLabel } }}</span>
          </section>
          <a [routerLink]="['/admin/housekeeping-maintenance/room-status-board']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.openBoard' | t }}</a>
        </header>

        <section class="hm-table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ 'housekeeping.changedOn' | t }}</th>
                <th>{{ 'housekeeping.category' | t }}</th>
                <th>{{ 'housekeeping.statusMovement' | t }}</th>
                <th>{{ 'housekeeping.reason' | t }}</th>
                <th>{{ 'housekeeping.source' | t }}</th>
                <th>{{ 'housekeeping.changedBy' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (item of pagedRows; track item.id) {
                <tr>
                  <td class="hm-date">{{ item.changedOnUtc | date: 'medium' }}</td>
                  <td><span class="hm-category" [ngClass]="categoryClass(item.statusCategory)">{{ categoryLabel(item.statusCategory) }}</span></td>
                  <td>
                    <section class="hm-movement">
                      <span class="hm-pill old" [ngClass]="statusClass(item.oldStatus)">{{ statusValueLabel(item.statusCategory, item.oldStatus) }}</span>
                      <span>{{ 'common.to' | t }}</span>
                      <span class="hm-pill" [ngClass]="statusClass(item.newStatus)">{{ statusValueLabel(item.statusCategory, item.newStatus) }}</span>
                    </section>
                  </td>
                  <td>
                    <strong>{{ item.reason || '--' }}</strong>
                    @if (item.remarks) {
                      <span>{{ item.remarks }}</span>
                    }
                  </td>
                  <td>
                    <strong>{{ item.sourceTransactionType || '--' }}</strong>
                    @if (item.sourceTransactionId) {
                      <span class="hm-source-id">{{ item.sourceTransactionId }}</span>
                    }
                  </td>
                  <td>{{ item.changedBy || '--' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="6" class="hm-empty">{{ loading ? ('housekeeping.loadingHistory' | t) : ('housekeeping.noStatusHistoryFound' | t) }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <section class="hm-history-cards">
          @for (item of pagedRows; track item.id) {
            <article class="hm-history-card">
              <header>
                <section>
                  <strong>{{ item.changedOnUtc | date: 'mediumDate' }}</strong>
                  <span>{{ item.changedOnUtc | date: 'shortTime' }}</span>
                </section>
                <span class="hm-category" [ngClass]="categoryClass(item.statusCategory)">{{ categoryLabel(item.statusCategory) }}</span>
              </header>
              <section class="hm-movement">
                <span class="hm-pill old" [ngClass]="statusClass(item.oldStatus)">{{ statusValueLabel(item.statusCategory, item.oldStatus) }}</span>
                <span>{{ 'common.to' | t }}</span>
                <span class="hm-pill" [ngClass]="statusClass(item.newStatus)">{{ statusValueLabel(item.statusCategory, item.newStatus) }}</span>
              </section>
              <section class="hm-card-detail">
                <span>{{ 'housekeeping.reason' | t }}</span>
                <strong>{{ item.reason || '--' }}</strong>
                @if (item.remarks) {
                  <p>{{ item.remarks }}</p>
                }
              </section>
              <footer>
                <span>{{ item.sourceTransactionType || ('housekeeping.manual' | t) }}</span>
                <span>{{ item.changedBy || '--' }}</span>
              </footer>
            </article>
          } @empty {
            <section class="hm-empty">{{ loading ? ('housekeeping.loadingHistory' | t) : ('housekeeping.noStatusHistoryFound' | t) }}</section>
          }
        </section>

        <app-amenity-pager
          [length]="rows.length"
          [pageIndex]="pageIndex"
          [pageSize]="pageSize"
          [pageSizeOptions]="[20, 50, 100]"
          [enableExport]="false"
          [enableDomSorting]="false"
          (page)="changePage($event)"
        />
      </section>
    </section>
  `,
  styles: [`
    :host { display: table-cell; width: auto; height: calc(100vh - 60px); min-width: 0; min-height: 0; vertical-align: top; background: #eef3f7; }
    .hm-page { display: grid; align-content: start; gap: 14px; width: 100%; height: calc(100vh - 60px); min-width: 0; min-height: 0; box-sizing: border-box; padding: clamp(10px, 1.6vw, 18px); padding-bottom: clamp(110px, 12vh, 150px); overflow-x: auto; overflow-y: auto; overscroll-behavior: contain; scrollbar-color: #91a5b9 #e6edf4; scrollbar-gutter: stable both-edges; scrollbar-width: thin; background: #eef3f7; color: #13263b; font-family: Raleway, Arial, sans-serif; }
    .hm-page > * { min-width: 0; }
    .hm-page::-webkit-scrollbar { width: 11px; height: 11px; }
    .hm-page::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-page::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    .hm-page::-webkit-scrollbar-thumb:hover { background: #6f849a; }
    .hm-heading { display: grid; grid-template-columns: minmax(0, 1fr) minmax(300px, 540px); gap: 14px; align-items: stretch; min-width: 0; padding: 16px; border: 1px solid #c8d3df; background: #fff; }
    .hm-heading p, .hm-heading h1 { margin: 0; }
    .hm-heading p { color: #3a6f84; font-size: 12px; font-weight: 900; text-transform: uppercase; }
    .hm-heading h1 { margin-top: 4px; color: #0b2b4c; font-size: 24px; line-height: 1.2; }
    .hm-heading > section:first-child > span { display: inline-block; margin-top: 7px; color: #5c6f85; font-size: 13px; font-weight: 800; }
    .hm-heading-metrics { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 10px; min-width: 0; }
    .hm-heading-metrics article, .hm-category-strip article { display: grid; align-content: space-between; min-height: 82px; padding: 13px; border: 1px solid #cbd6e2; background: #f9fbfd; }
    .hm-heading-metrics span, .hm-category-strip span { color: #61728a; font-size: 12px; font-weight: 900; }
    .hm-heading-metrics strong, .hm-category-strip strong { color: #09223d; font-size: 22px; line-height: 1.1; overflow-wrap: anywhere; }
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
    .hm-category-strip { display: grid; grid-template-columns: repeat(auto-fit, minmax(145px, 1fr)); gap: 10px; min-width: 0; }
    .hm-category-strip article { min-height: 78px; border-top: 4px solid #64748b; }
    .hm-category-strip .occupancy { border-top-color: #0284c7; }
    .hm-category-strip .housekeeping { border-top-color: #15803d; }
    .hm-category-strip .maintenance { border-top-color: #b91c1c; }
    .hm-category-strip .operational { border-top-color: #7c3aed; }
    .hm-board { min-width: 0; border: 1px solid #c8d3df; background: #fff; }
    .hm-board > header { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 13px 14px; border-bottom: 1px solid #d9e2ec; background: #f8fafc; }
    .hm-board h2 { margin: 0; color: #173654; font-size: 16px; }
    .hm-board header span { color: #64748b; font-size: 12px; font-weight: 800; }
    .hm-board > header a { min-width: 112px; }
    .hm-table-wrap { width: 100%; max-width: 100%; overflow-x: auto; overflow-y: hidden; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .hm-table-wrap::-webkit-scrollbar { height: 10px; }
    .hm-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    table { width: 100%; min-width: max(1040px, 100%); border-collapse: collapse; }
    th, td { padding: 11px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: middle; }
    th { position: sticky; top: 0; z-index: 1; background: #eef3f8; color: #425670; font-size: 12px; font-weight: 900; }
    tbody tr:hover { background: #f8fbfd; }
    td strong { color: #183855; font-weight: 900; }
    td span { display: block; margin-top: 3px; color: #64748b; font-size: 12px; font-weight: 700; }
    .hm-date { color: #173654; font-weight: 800; white-space: nowrap; }
    .hm-category { display: inline-flex; align-items: center; justify-content: center; min-width: 118px; min-height: 26px; padding: 3px 8px; border: 1px solid #cbd5e1; background: #f8fafc; color: #102033; font-size: 12px; font-weight: 900; }
    .hm-category.occupancy { border-color: #93c5fd; background: #eff6ff; color: #1d4e89; }
    .hm-category.housekeeping { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-category.maintenance { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-category.operational { border-color: #c4b5fd; background: #f5f3ff; color: #5b21b6; }
    .hm-movement { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
    .hm-movement > span:not(.hm-pill) { margin: 0; color: #718096; font-size: 11px; font-weight: 900; text-transform: uppercase; }
    .hm-pill { display: inline-flex; align-items: center; justify-content: center; min-width: 82px; min-height: 24px; margin: 0; padding: 3px 8px; border: 1px solid #cbd5e1; background: #f8fafc; color: #102033; font-size: 12px; font-weight: 900; }
    .hm-pill.old { opacity: .82; }
    .hm-pill.clean, .hm-pill.inspected, .hm-pill.none, .hm-pill.vacant, .hm-pill.active { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-pill.dirty, .hm-pill.incleaning, .hm-pill.undermaintenance, .hm-pill.reserved, .hm-pill.duein, .hm-pill.dueout { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-pill.occupied, .hm-pill.checkedout, .hm-pill.outofservice, .hm-pill.outoforder, .hm-pill.inactive, .hm-pill.blocked { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-source-id { max-width: 260px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .hm-empty { padding: 24px; color: #64748b; text-align: center; font-weight: 900; }
    .hm-history-cards { display: none; }
    @media (max-width: 1500px) {
      .hm-heading { grid-template-columns: 1fr; }
    }
    @media (max-width: 991px) {
      :host { display: block; height: auto; }
      .hm-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
    }
    @media (max-width: 900px) {
      .hm-toolbar { grid-template-columns: 1fr 1fr; }
      .hm-table-wrap { display: none; }
      .hm-history-cards { display: grid; gap: 10px; padding: 12px; }
      .hm-history-card { display: grid; gap: 11px; padding: 12px; border: 1px solid #d4dee9; background: #fff; }
      .hm-history-card header { display: flex; justify-content: space-between; gap: 10px; align-items: flex-start; padding: 0; border: 0; background: transparent; }
      .hm-history-card header strong { color: #082b4f; font-size: 15px; }
      .hm-history-card header span:not(.hm-category) { display: block; margin-top: 3px; color: #66788d; font-size: 12px; font-weight: 800; }
      .hm-card-detail { display: grid; gap: 3px; }
      .hm-card-detail > span { color: #64748b; font-size: 11px; font-weight: 900; text-transform: uppercase; }
      .hm-card-detail strong { color: #173654; }
      .hm-card-detail p { margin: 0; color: #61728a; font-size: 12px; font-weight: 700; }
      .hm-history-card footer { display: flex; justify-content: space-between; gap: 10px; color: #64748b; font-size: 12px; font-weight: 900; }
    }
    @media (max-width: 560px) {
      .hm-page { padding: 8px; padding-bottom: 70px; }
      .hm-heading, .hm-toolbar { padding: 12px; }
      .hm-heading h1 { font-size: 20px; }
      .hm-heading-metrics, .hm-toolbar, .hm-category-strip { grid-template-columns: 1fr; }
      .hm-toolbar-actions-only { justify-content: stretch; }
      .hm-board > header { align-items: stretch; flex-direction: column; }
      .hm-movement { align-items: stretch; }
      .hm-pill { flex: 1 1 100%; }
    }
  `],
})
export class RoomStatusHistoryPageComponent implements OnInit, OnDestroy {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly service = inject(HousekeepingMaintenanceService);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
  hotels: HotelPropertyListItem[] = [];
  rooms: RoomMaster[] = [];
  hotelId = '';
  roomId = '';
  fromDate = '';
  toDate = '';
  statusCategory = '';
  loading = false;
  errorMessage = '';
  rows: RoomStatusHistory[] = [];
  page = 1;
  pageSize = 20;

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? this.t('master.selectHotel', 'Select Hotel');
  }

  get selectedRoom() {
    return this.rooms.find(room => room.roomId === this.roomId);
  }

  get selectedRoomLabel() {
    const room = this.selectedRoom;
    return room ? `${room.roomNumber} - ${room.roomTypeName}` : this.t('housekeeping.selectRoom', 'Select Room');
  }

  get latestCategory() {
    return this.rows.length > 0 ? this.categoryLabel(this.rows[0].statusCategory) : '--';
  }

  get categoryCards() {
    return [
      { labelKey: 'housekeeping.category.OccupancyStatus', value: this.countCategory('OccupancyStatus'), tone: 'occupancy' },
      { labelKey: 'housekeeping.category.HousekeepingStatus', value: this.countCategory('HousekeepingStatus'), tone: 'housekeeping' },
      { labelKey: 'housekeeping.category.MaintenanceStatus', value: this.countCategory('MaintenanceStatus'), tone: 'maintenance' },
      { labelKey: 'housekeeping.category.OperationalStatus', value: this.countCategory('OperationalStatus'), tone: 'operational' },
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

  ngOnInit() {
    this.hotelId = this.route.snapshot.queryParamMap.get('hotelId') ?? '';
    this.roomId = this.route.snapshot.queryParamMap.get('roomId') ?? '';
    this.registerShellFilters();
    this.loadHotels();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.roomId = '';
    this.rows = [];
    this.rooms = [];
    this.resetPagination();
    this.registerShellFilters();
    if (hotelId) this.loadRooms(true);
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
        }
        this.registerShellFilters();
        if (this.hotelId) this.loadRooms(true);
      },
      error: () => {
        this.errorMessage = this.t('housekeeping.error.loadHotels', 'Unable to load hotels.');
      },
    });
  }

  private loadRooms(loadHistory = false) {
    if (!this.hotelId) return;
    this.roomApi.listRooms(this.hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }).subscribe({
      next: response => {
        this.rooms = response.items ?? [];
        if (!this.roomId && this.rooms.length > 0) {
          this.roomId = this.rooms[0].roomId;
        }
        this.registerShellFilters();
        if (loadHistory && this.roomId) this.load();
      },
      error: () => {
        this.errorMessage = this.t('housekeeping.error.loadRooms', 'Unable to load rooms.');
      },
    });
  }

  load() {
    if (!this.roomId) {
      this.rows = [];
      return;
    }
    this.loading = true;
    this.errorMessage = '';
    this.service.roomStatusHistory(this.roomId, {
      fromDate: this.fromDate,
      toDate: this.toDate,
      statusCategory: this.statusCategory,
    }).subscribe({
      next: response => { this.rows = response.items ?? []; this.loading = false; },
      error: () => { this.errorMessage = this.t('housekeeping.error.loadHistory', 'Unable to load room status history.'); this.loading = false; },
    });
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
  }

  categoryLabel(category: string) {
    return this.t(
      `housekeeping.category.${category}`,
      category.replace('Status', '').replace(/([a-z])([A-Z])/g, '$1 $2')
    );
  }

  categoryClass(category: string) {
    return category.toLowerCase().replace('status', '');
  }

  statusClass(status?: string | null) {
    return (status || '').toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  statusValueLabel(category: string, status?: string | null) {
    if (!status) {
      return '--';
    }

    const group = this.statusGroup(category);
    return group
      ? this.t(`roomStatus.${group}.${status}`, this.splitEnumLabel(status))
      : this.splitEnumLabel(status);
  }

  private countCategory(category: string) {
    return this.rows.filter(item => item.statusCategory === category).length;
  }

  private statusGroup(category: string) {
    switch (category) {
      case 'OccupancyStatus':
        return 'occupancy';
      case 'HousekeepingStatus':
        return 'housekeeping';
      case 'MaintenanceStatus':
        return 'maintenance';
      case 'OperationalStatus':
        return 'operational';
      default:
        return '';
    }
  }

  private splitEnumLabel(value: string) {
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private resetPagination() {
    this.page = 1;
  }

  private registerShellFilters(): void {
    const config = this.historyShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private historyShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'housekeeping-room-status-history',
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
          id: 'roomId',
          label: this.t('housekeeping.room', 'Room'),
          type: 'select',
          options: this.roomOptions(),
          width: 'lg',
          disabled: !this.hotelId || !this.rooms.length,
        },
        {
          id: 'fromDate',
          label: this.t('common.from', 'From'),
          type: 'date',
          width: 'sm',
        },
        {
          id: 'toDate',
          label: this.t('common.to', 'To'),
          type: 'date',
          width: 'sm',
        },
        {
          id: 'statusCategory',
          label: this.t('housekeeping.category', 'Category'),
          type: 'select',
          options: this.categoryOptions(),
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
      roomId: this.roomId,
      fromDate: this.fromDate,
      toDate: this.toDate,
      statusCategory: this.statusCategory,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] || '';
    this.roomId = values['roomId'] || '';
    this.fromDate = values['fromDate'] || '';
    this.toDate = values['toDate'] || '';
    this.statusCategory = values['statusCategory'] || '';
    this.resetPagination();
    if (this.hotelId !== previousHotelId) {
      this.rows = [];
      this.rooms = [];
      this.registerShellFilters();
      if (this.hotelId) this.loadRooms(true);
      return;
    }

    this.registerShellFilters();
    this.load();
  }

  private hotelOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('master.selectHotel', 'Select hotel'), value: '' },
      ...this.hotels.map(hotel => ({ label: hotel.hotelName, value: hotel.hotelId })),
    ];
  }

  private roomOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('housekeeping.selectRoom', 'Select room'), value: '' },
      ...this.rooms.map(room => ({ label: `${room.roomNumber} - ${room.roomTypeName}`, value: room.roomId })),
    ];
  }

  private categoryOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      { label: this.categoryLabel('OccupancyStatus'), value: 'OccupancyStatus' },
      { label: this.categoryLabel('HousekeepingStatus'), value: 'HousekeepingStatus' },
      { label: this.categoryLabel('MaintenanceStatus'), value: 'MaintenanceStatus' },
      { label: this.categoryLabel('OperationalStatus'), value: 'OperationalStatus' },
    ];
  }
}
