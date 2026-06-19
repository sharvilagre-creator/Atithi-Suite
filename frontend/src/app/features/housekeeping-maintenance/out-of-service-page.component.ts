import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { HotelPropertyListItem } from '../../core/models/hotel-property.model';
import { ROOM_BLOCK_STATUSES, ROOM_BLOCK_TYPES, type RoomMaintenanceBlock } from '../../core/models/housekeeping-maintenance.model';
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
  selector: 'app-out-of-service-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, AmenityPagerComponent],
  template: `
    <section class="hm-page">
      <header class="hm-heading">
        <section>
          <p>{{ 'housekeeping.module' | t }}</p>
          <h1>{{ 'housekeeping.blocks.title' | t }}</h1>
          <span>{{ selectedHotelName }} | {{ selectedRoomLabel }} | {{ selectedFilterLabel }}</span>
        </section>
        <section class="hm-heading-metrics" [attr.aria-label]="'housekeeping.blocks.metrics' | t">
          <article>
            <span>{{ 'housekeeping.activeBlocks' | t }}</span>
            <strong>{{ activeBlockCount }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.currentBlocks' | t }}</span>
            <strong>{{ currentBlockCount }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.blockType.OutOfOrder' | t }}</span>
            <strong>{{ outOfOrderCount }}</strong>
          </article>
        </section>
      </header>

      @if (errorMessage) {
        <section class="hm-alert">{{ errorMessage }}</section>
      }

      <header class="hm-toolbar hm-toolbar-actions-only">
        <button class="hm-primary" type="button" (click)="applyFilters()" [disabled]="!hotelId || loading">
          {{ loading ? ('common.searching' | t) : ('common.search' | t) }}
        </button>
      </header>

      <section class="hm-summary">
        @for (card of blockCards; track card.labelKey) {
          <article [ngClass]="card.tone">
            <span>{{ card.labelKey | t }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="hm-create-panel">
        <header>
          <section>
            <h2>{{ 'housekeeping.blocks.blockRoom' | t }}</h2>
            <span>{{ 'housekeeping.blocks.dateRule' | t }}</span>
          </section>
          <button class="hm-primary" type="button" (click)="create()" [disabled]="!hotelId || !form.roomId || !form.reason">
            {{ 'housekeeping.blocks.blockRoom' | t }}
          </button>
        </header>
        <section class="hm-form">
          <label>
            <span>{{ 'housekeeping.room' | t }}</span>
            <select [(ngModel)]="form.roomId">
              <option value="">{{ 'housekeeping.selectRoom' | t }}</option>
              @for (room of rooms; track room.roomId) {
                <option [value]="room.roomId">{{ room.roomNumber }} - {{ room.roomTypeName }}</option>
              }
            </select>
          </label>
          <label>
            <span>{{ 'housekeeping.blockType' | t }}</span>
            <select [(ngModel)]="form.blockType">
              @for (type of blockTypes; track type) { <option [value]="type">{{ blockTypeLabel(type) }}</option> }
            </select>
          </label>
          <label>
            <span>{{ 'housekeeping.reason' | t }}</span>
            <input [(ngModel)]="form.reason" [placeholder]="'housekeeping.reasonPlaceholder' | t" />
          </label>
          <label>
            <span>{{ 'common.from' | t }}</span>
            <input type="date" [(ngModel)]="form.fromDate" />
          </label>
          <label>
            <span>{{ 'common.to' | t }}</span>
            <input type="date" [(ngModel)]="form.toDate" />
          </label>
          <label class="hm-description">
            <span>{{ 'common.description' | t }}</span>
            <textarea rows="3" [(ngModel)]="form.description" [placeholder]="'housekeeping.additionalNotes' | t"></textarea>
          </label>
        </section>
      </section>

      <section class="hm-board">
        <header>
          <section>
            <h2>{{ 'housekeeping.blocks.register' | t }}</h2>
            <span>{{ selectedFilterLabel }}</span>
          </section>
          <section class="hm-board-links">
            <a [routerLink]="['/admin/housekeeping-maintenance/dashboard']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.dashboard.shortTitle' | t }}</a>
            <a [routerLink]="['/admin/housekeeping-maintenance/room-status-board']" [queryParams]="{ hotelId: hotelId, roomId: roomIdFilter }">{{ 'housekeeping.board.shortTitle' | t }}</a>
            <a [routerLink]="['/admin/housekeeping-maintenance/maintenance-requests']" [queryParams]="{ hotelId: hotelId, roomId: roomIdFilter }">{{ 'housekeeping.requests.shortTitle' | t }}</a>
          </section>
        </header>

        <section class="hm-table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ 'housekeeping.room' | t }}</th>
                <th>{{ 'housekeeping.type' | t }}</th>
                <th>{{ 'housekeeping.reason' | t }}</th>
                <th>{{ 'housekeeping.dates' | t }}</th>
                <th>{{ 'housekeeping.nights' | t }}</th>
                <th>{{ 'common.status' | t }}</th>
                <th>{{ 'housekeeping.released' | t }}</th>
                <th>{{ 'common.actions' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (block of pagedRows; track block.id) {
                <tr>
                  <td><strong class="hm-room-number">{{ block.roomNumber }}</strong><span>{{ block.roomTypeName }}</span></td>
                  <td><span class="hm-type" [ngClass]="typeClass(block.blockType)">{{ blockTypeLabel(block.blockType) }}</span></td>
                  <td><strong>{{ block.reason }}</strong><span>{{ block.description || '--' }}</span></td>
                  <td>{{ block.fromDate }}<span>{{ 'common.to' | t }} {{ block.toDate }}</span></td>
                  <td>{{ blockedNights(block) }}</td>
                  <td><span class="hm-pill" [ngClass]="statusClass(block.blockStatus)">{{ blockStatusLabel(block.blockStatus) }}</span></td>
                  <td>{{ block.releasedOnUtc ? (block.releasedOnUtc | date: 'short') : '--' }}</td>
                  <td class="hm-actions">
                    <button class="hm-action hm-action-release" type="button" (click)="release(block)" [disabled]="block.blockStatus !== 'Active'">{{ 'housekeeping.release' | t }}</button>
                    <button class="hm-action hm-action-cancel" type="button" (click)="cancel(block)" [disabled]="block.blockStatus !== 'Active'">{{ 'common.cancel' | t }}</button>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="8" class="hm-empty">{{ loading ? ('housekeeping.loadingBlocks' | t) : ('housekeeping.noRoomBlocksFound' | t) }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <section class="hm-block-cards">
          @for (block of pagedRows; track block.id) {
            <article class="hm-block-card">
              <header>
                <section>
                  <strong>{{ block.roomNumber }}</strong>
                  <span>{{ block.roomTypeName }} | {{ block.reason }}</span>
                </section>
                <span class="hm-pill" [ngClass]="statusClass(block.blockStatus)">{{ blockStatusLabel(block.blockStatus) }}</span>
              </header>
              <section class="hm-card-status">
                <span class="hm-type" [ngClass]="typeClass(block.blockType)">{{ blockTypeLabel(block.blockType) }}</span>
                <span>{{ 'housekeeping.nightsCount' | t:{ count: blockedNights(block) } }}</span>
              </section>
              <p>{{ block.description || ('housekeeping.noAdditionalDescription' | t) }}</p>
              <section class="hm-card-detail">
                <span>{{ 'common.from' | t }}</span>
                <strong>{{ block.fromDate }}</strong>
                <span>{{ 'common.to' | t }}</span>
                <strong>{{ block.toDate }}</strong>
                <span>{{ 'housekeeping.released' | t }}</span>
                <strong>{{ block.releasedOnUtc ? (block.releasedOnUtc | date: 'short') : '--' }}</strong>
              </section>
              <footer class="hm-actions">
                <button class="hm-action hm-action-release" type="button" (click)="release(block)" [disabled]="block.blockStatus !== 'Active'">{{ 'housekeeping.release' | t }}</button>
                <button class="hm-action hm-action-cancel" type="button" (click)="cancel(block)" [disabled]="block.blockStatus !== 'Active'">{{ 'common.cancel' | t }}</button>
              </footer>
            </article>
          } @empty {
            <section class="hm-empty">{{ loading ? ('housekeeping.loadingBlocks' | t) : ('housekeeping.noRoomBlocksFound' | t) }}</section>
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
    input, select, textarea { width: 100%; min-width: 0; box-sizing: border-box; border: 1px solid #b9c7d6; background: #fff; color: #10243a; padding: 0 10px; font: inherit; }
    input, select { height: 38px; }
    textarea { min-height: 86px; padding-top: 8px; padding-bottom: 8px; resize: vertical; }
    input:focus, select:focus, textarea:focus { outline: 2px solid #95c3d5; outline-offset: 1px; }
    button, a { min-height: 34px; box-sizing: border-box; border: 1px solid #8fa1b6; background: #fff; color: #102d4e; padding: 7px 10px; font-weight: 900; text-align: center; text-decoration: none; white-space: nowrap; }
    .hm-primary { width: 100%; min-height: 38px; border-color: #0c4a6e; background: #0c4a6e; color: #fff; }
    button:not(:disabled):hover, a:hover { border-color: #0c4a6e; background: #e8f4f8; }
    .hm-primary:not(:disabled):hover { background: #083b58; color: #fff; }
    button:disabled { opacity: .45; cursor: not-allowed; }
    .hm-alert { padding: 12px 14px; border: 1px solid #e4a8a8; background: #fff5f5; color: #8a2626; font-weight: 900; }
    .hm-summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(135px, 1fr)); gap: 10px; min-width: 0; }
    .hm-summary article { min-height: 84px; border-top: 4px solid #64748b; }
    .hm-summary .active { border-top-color: #d97706; }
    .hm-summary .current { border-top-color: #0284c7; }
    .hm-summary .service { border-top-color: #7c3aed; }
    .hm-summary .order { border-top-color: #b91c1c; }
    .hm-summary .released { border-top-color: #15803d; }
    .hm-summary .nights { border-top-color: #475569; }
    .hm-create-panel, .hm-board { min-width: 0; border: 1px solid #c8d3df; background: #fff; }
    .hm-create-panel > header, .hm-board > header { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 13px 14px; border-bottom: 1px solid #d9e2ec; background: #f8fafc; }
    .hm-create-panel h2, .hm-board h2 { margin: 0; color: #173654; font-size: 16px; }
    .hm-create-panel header span, .hm-board header span { color: #64748b; font-size: 12px; font-weight: 800; }
    .hm-create-panel > header .hm-primary { max-width: 160px; }
    .hm-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 10px; align-items: end; min-width: 0; padding: 12px; }
    .hm-description { grid-column: auto; }
    .hm-board-links { display: flex; gap: 8px; }
    .hm-board-links a { min-width: 96px; }
    .hm-table-wrap { width: 100%; max-width: 100%; overflow-x: auto; overflow-y: hidden; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .hm-table-wrap::-webkit-scrollbar { height: 10px; }
    .hm-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    table { width: 100%; min-width: max(1120px, 100%); border-collapse: collapse; }
    th, td { padding: 11px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: middle; }
    th { position: sticky; top: 0; z-index: 1; background: #eef3f8; color: #425670; font-size: 12px; font-weight: 900; }
    tbody tr:hover { background: #f8fbfd; }
    td strong { color: #183855; font-weight: 900; }
    td span { display: block; color: #64748b; font-size: 12px; }
    .hm-room-number { color: #082b4f; font-size: 14px; }
    .hm-pill, .hm-type { display: inline-flex; align-items: center; justify-content: center; min-width: 96px; min-height: 24px; padding: 3px 8px; border: 1px solid #cbd5e1; background: #f8fafc; color: #102033; font-size: 12px; font-weight: 900; }
    .hm-pill.active { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-pill.released { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-pill.cancelled, .hm-pill.expired { border-color: #cbd5e1; background: #f1f5f9; color: #64748b; }
    .hm-type.outofservice { border-color: #c4b5fd; background: #f5f3ff; color: #5b21b6; }
    .hm-type.outoforder { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-type.maintenance, .hm-type.renovation { border-color: #93c5fd; background: #eff6ff; color: #1d4e89; }
    .hm-type.deepcleaning, .hm-type.ownerblocked { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-actions { display: grid; grid-template-columns: repeat(2, minmax(82px, 1fr)); gap: 6px; }
    .hm-actions button { width: 100%; min-height: 31px; padding: 6px 8px; }
    .hm-empty { padding: 28px; color: #64748b; text-align: center; font-weight: 900; }
    .hm-block-cards { display: none; }
    @media (max-width: 1500px) {
      .hm-heading { grid-template-columns: 1fr; }
      .hm-description { grid-column: 1 / -1; }
    }
    @media (max-width: 991px) {
      :host { display: block; height: auto; }
      .hm-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
    }
    @media (max-width: 900px) {
      .hm-toolbar, .hm-form { grid-template-columns: 1fr 1fr; }
      .hm-summary { grid-template-columns: 1fr 1fr; }
      .hm-description { grid-column: 1 / -1; }
      .hm-create-panel > header { align-items: stretch; flex-direction: column; }
      .hm-create-panel > header .hm-primary { max-width: none; }
      .hm-table-wrap { display: none; }
      .hm-block-cards { display: grid; gap: 10px; padding: 12px; }
      .hm-block-card { display: grid; gap: 11px; padding: 12px; border: 1px solid #d4dee9; background: #fff; }
      .hm-block-card header { display: flex; justify-content: space-between; gap: 10px; align-items: flex-start; padding: 0; border: 0; background: transparent; }
      .hm-block-card strong { color: #082b4f; font-size: 18px; }
      .hm-block-card header span:not(.hm-pill) { display: block; margin-top: 3px; color: #66788d; font-size: 12px; font-weight: 800; }
      .hm-block-card p { margin: 0; color: #435872; font-size: 13px; line-height: 1.45; }
      .hm-card-status { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
      .hm-card-status > span:not(.hm-type) { color: #64748b; font-size: 12px; font-weight: 900; }
      .hm-card-detail { display: grid; grid-template-columns: auto 1fr; gap: 4px 10px; align-items: baseline; }
      .hm-card-detail span { color: #64748b; font-size: 11px; font-weight: 900; text-transform: uppercase; }
      .hm-card-detail strong { color: #173654; font-size: 12px; }
    }
    @media (max-width: 560px) {
      .hm-page { padding: 8px; padding-bottom: 70px; }
      .hm-heading, .hm-toolbar, .hm-form { padding: 12px; }
      .hm-heading h1 { font-size: 20px; }
      .hm-heading-metrics, .hm-toolbar, .hm-form, .hm-summary { grid-template-columns: 1fr; }
      .hm-toolbar-actions-only { justify-content: stretch; }
      .hm-board > header { align-items: stretch; flex-direction: column; }
      .hm-board-links { flex-direction: column; }
      .hm-actions { grid-template-columns: 1fr 1fr; }
      .hm-card-detail { grid-template-columns: 1fr; }
    }
  `],
})
export class OutOfServicePageComponent implements OnInit, OnDestroy {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly service = inject(HousekeepingMaintenanceService);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
  readonly blockTypes = ROOM_BLOCK_TYPES;
  readonly blockStatuses = ROOM_BLOCK_STATUSES;
  hotels: HotelPropertyListItem[] = [];
  rooms: RoomMaster[] = [];
  hotelId = '';
  roomIdFilter = '';
  blockType = '';
  blockStatus = 'Active';
  fromDate = '';
  toDate = '';
  loading = false;
  errorMessage = '';
  rows: RoomMaintenanceBlock[] = [];
  page = 1;
  pageSize = 20;
  form = {
    roomId: '',
    blockType: 'OutOfService',
    reason: '',
    fromDate: new Date().toISOString().slice(0, 10),
    toDate: new Date(Date.now() + 86400000).toISOString().slice(0, 10),
    description: '',
    roomRowVersion: '',
  };

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? this.t('master.selectHotel', 'Select Hotel');
  }

  get selectedRoomLabel() {
    const room = this.rooms.find(item => item.roomId === this.roomIdFilter);
    return room ? `${room.roomNumber} - ${room.roomTypeName}` : this.t('housekeeping.allRooms', 'All Rooms');
  }

  get activeBlockCount() {
    return this.rows.filter(block => block.blockStatus === 'Active').length;
  }

  get currentBlockCount() {
    const today = new Date().toISOString().slice(0, 10);
    return this.rows.filter(block => block.blockStatus === 'Active' && block.fromDate <= today && block.toDate > today).length;
  }

  get outOfServiceCount() {
    return this.rows.filter(block => block.blockType === 'OutOfService').length;
  }

  get outOfOrderCount() {
    return this.rows.filter(block => block.blockType === 'OutOfOrder').length;
  }

  get releasedCount() {
    return this.rows.filter(block => block.blockStatus === 'Released').length;
  }

  get blockedNightCount() {
    return this.rows.reduce((total, block) => total + this.blockedNights(block), 0);
  }

  get blockCards() {
    return [
      { labelKey: 'housekeeping.activeBlocks', value: this.activeBlockCount, tone: 'active' },
      { labelKey: 'housekeeping.currentBlocks', value: this.currentBlockCount, tone: 'current' },
      { labelKey: 'housekeeping.blockType.OutOfService', value: this.outOfServiceCount, tone: 'service' },
      { labelKey: 'housekeeping.blockType.OutOfOrder', value: this.outOfOrderCount, tone: 'order' },
      { labelKey: 'housekeeping.released', value: this.releasedCount, tone: 'released' },
      { labelKey: 'housekeeping.blockedNights', value: this.blockedNightCount, tone: 'nights' },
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
      this.roomIdFilter && `${this.t('housekeeping.room', 'Room')}: ${this.selectedRoomLabel}`,
      this.blockType && `${this.t('housekeeping.type', 'Type')}: ${this.blockTypeLabel(this.blockType)}`,
      this.blockStatus && `${this.t('common.status', 'Status')}: ${this.blockStatusLabel(this.blockStatus)}`,
      this.fromDate && `${this.t('common.from', 'From')}: ${this.fromDate}`,
      this.toDate && `${this.t('common.to', 'To')}: ${this.toDate}`,
    ].filter(Boolean);
    return filters.length ? filters.join(' | ') : this.t('housekeeping.allRoomBlocks', 'All room blocks');
  }

  ngOnInit() {
    this.hotelId = this.route.snapshot.queryParamMap.get('hotelId') ?? '';
    this.roomIdFilter = this.route.snapshot.queryParamMap.get('roomId') ?? '';
    this.form.roomId = this.roomIdFilter;
    this.registerShellFilters();
    this.loadHotels();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.roomIdFilter = '';
    this.form.roomId = '';
    this.rooms = [];
    this.resetPagination();
    this.registerShellFilters();
    if (hotelId) {
      this.loadRooms();
      this.load();
    }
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

  private loadRooms(loadBlocks = false) {
    if (!this.hotelId) return;
    this.roomApi.listRooms(this.hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }).subscribe({
      next: response => {
        this.rooms = response.items ?? [];
        if (this.roomIdFilter && !this.form.roomId) this.form.roomId = this.roomIdFilter;
        this.registerShellFilters();
        if (loadBlocks) this.load();
      },
      error: () => {
        this.errorMessage = this.t('housekeeping.error.loadRooms', 'Unable to load rooms.');
      },
    });
  }

  private selectedRoomNumber(roomId: string) {
    return this.rooms.find(room => room.roomId === roomId)?.roomNumber ?? '';
  }

  load() {
    if (!this.hotelId) {
      this.rows = [];
      return;
    }
    this.loading = true;
    this.errorMessage = '';
    this.service.roomBlocks(this.hotelId, {
      roomNumber: this.selectedRoomNumber(this.roomIdFilter),
      blockType: this.blockType,
      blockStatus: this.blockStatus,
      fromDate: this.fromDate,
      toDate: this.toDate,
    }).subscribe({
      next: response => { this.rows = response.items ?? []; this.loading = false; },
      error: () => { this.errorMessage = this.t('housekeeping.error.loadBlocks', 'Unable to load room blocks.'); this.loading = false; },
    });
  }

  create() {
    if (this.form.toDate <= this.form.fromDate) {
      this.errorMessage = this.t('housekeeping.validation.toDateAfterFromDate', 'To date must be after from date.');
      return;
    }
    this.service.createRoomBlock(this.form.roomId, { hotelId: this.hotelId, ...this.form }).subscribe(() => this.load());
  }

  release(block: RoomMaintenanceBlock) {
    const releaseRemarks = window.prompt(this.t('housekeeping.prompt.releaseRemarks', 'Release remarks'), block.releaseRemarks || '');
    this.service.releaseRoomBlock(block.id, { blockRowVersion: block.rowVersion, releaseRemarks }).subscribe(() => this.load());
  }

  cancel(block: RoomMaintenanceBlock) {
    const remarks = window.prompt(this.t('housekeeping.prompt.cancelRemarks', 'Cancel remarks'), '');
    this.service.cancelRoomBlock(block.id, { blockRowVersion: block.rowVersion, remarks }).subscribe(() => this.load());
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
  }

  blockedNights(block: RoomMaintenanceBlock) {
    const diff = Date.parse(block.toDate) - Date.parse(block.fromDate);
    if (Number.isNaN(diff)) return 0;
    return Math.max(0, Math.round(diff / 86400000));
  }

  blockTypeLabel(type: string) {
    return this.t(`housekeeping.blockType.${type}`, this.splitEnumLabel(type));
  }

  blockStatusLabel(status: string) {
    return this.t(`housekeeping.blockStatus.${status}`, this.splitEnumLabel(status));
  }

  statusClass(status: string) {
    return status.toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  typeClass(type: string) {
    return type.toLowerCase().replace(/[^a-z0-9]/g, '');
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
    const config = this.blocksShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private blocksShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'housekeeping-out-of-service',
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
          id: 'roomIdFilter',
          label: this.t('housekeeping.room', 'Room'),
          type: 'select',
          options: this.roomOptions(),
          width: 'lg',
          disabled: !this.hotelId || !this.rooms.length,
        },
        {
          id: 'blockType',
          label: this.t('housekeeping.blockType', 'Block Type'),
          type: 'select',
          options: this.blockTypeOptions(),
        },
        {
          id: 'blockStatus',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: this.blockStatusOptions(),
          defaultValue: 'Active',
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
      ],
      values: this.shellFilterValues(),
      apply: values => this.applyShellFilters(values),
      clear: values => this.applyShellFilters(values),
    };
  }

  private shellFilterValues(): ShellTopFilterValues {
    return {
      hotelId: this.hotelId,
      roomIdFilter: this.roomIdFilter,
      blockType: this.blockType,
      blockStatus: this.blockStatus,
      fromDate: this.fromDate,
      toDate: this.toDate,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] || '';
    this.roomIdFilter = values['roomIdFilter'] || '';
    this.form.roomId = this.roomIdFilter;
    this.blockType = values['blockType'] || '';
    this.blockStatus = values['blockStatus'] || '';
    this.fromDate = values['fromDate'] || '';
    this.toDate = values['toDate'] || '';
    this.resetPagination();
    if (this.hotelId !== previousHotelId) {
      this.rooms = [];
      this.registerShellFilters();
      if (this.hotelId) this.loadRooms(true);
      else this.load();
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
      { label: this.t('housekeeping.allRooms', 'All rooms'), value: '' },
      ...this.rooms.map(room => ({ label: `${room.roomNumber} - ${room.roomTypeName}`, value: room.roomId })),
    ];
  }

  private blockTypeOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...this.blockTypes.map(type => ({ label: this.blockTypeLabel(type), value: type })),
    ];
  }

  private blockStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...this.blockStatuses.map(status => ({ label: this.blockStatusLabel(status), value: status })),
    ];
  }
}
