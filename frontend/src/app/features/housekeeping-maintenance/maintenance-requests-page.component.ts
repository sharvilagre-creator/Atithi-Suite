import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { HotelPropertyListItem } from '../../core/models/hotel-property.model';
import { MAINTENANCE_REQUEST_STATUSES, TASK_PRIORITIES, type MaintenanceRequest } from '../../core/models/housekeeping-maintenance.model';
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
  selector: 'app-maintenance-requests-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, AmenityPagerComponent],
  template: `
    <section class="hm-page">
      <header class="hm-heading">
        <section>
          <p>{{ 'housekeeping.module' | t }}</p>
          <h1>{{ 'housekeeping.requests.title' | t }}</h1>
          <span>{{ selectedHotelName }} | {{ selectedRoomLabel }} | {{ selectedFilterLabel }}</span>
        </section>
        <section class="hm-heading-metrics" [attr.aria-label]="'housekeeping.requests.metrics' | t">
          <article>
            <span>{{ 'housekeeping.totalRequests' | t }}</span>
            <strong>{{ rows.length }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.activeWork' | t }}</span>
            <strong>{{ activeWorkCount }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.priority.Urgent' | t }}</span>
            <strong>{{ urgentCount }}</strong>
          </article>
        </section>
      </header>

      @if (errorMessage) {
        <section class="hm-alert">{{ errorMessage }}</section>
      }

      <header class="hm-toolbar">
        <label>
          <span>{{ 'housekeeping.issue' | t }}</span>
          <input [(ngModel)]="issueType" [placeholder]="'housekeeping.issuePlaceholder' | t" />
        </label>
        <button class="hm-primary" type="button" (click)="applyFilters()" [disabled]="!hotelId || loading">
          {{ loading ? ('common.searching' | t) : ('common.search' | t) }}
        </button>
      </header>

      <section class="hm-summary">
        @for (card of requestCards; track card.labelKey) {
          <article [ngClass]="card.tone">
            <span>{{ card.labelKey | t }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="hm-create-panel">
        <header>
          <section>
            <h2>{{ 'housekeeping.requests.newRequest' | t }}</h2>
            <span>{{ selectedHotelName }}</span>
          </section>
          <button class="hm-primary" type="button" (click)="create()" [disabled]="!hotelId || !form.roomId || !form.issueType || !form.description">
            {{ 'housekeeping.requests.createRequest' | t }}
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
            <span>{{ 'housekeeping.issueType' | t }}</span>
            <input [(ngModel)]="form.issueType" [placeholder]="'housekeeping.issueTypePlaceholder' | t" />
          </label>
          <label>
            <span>{{ 'housekeeping.priority' | t }}</span>
            <select [(ngModel)]="form.priority">
              @for (item of priorities; track item) { <option [value]="item">{{ priorityLabel(item) }}</option> }
            </select>
          </label>
          <label class="hm-description">
            <span>{{ 'common.description' | t }}</span>
            <textarea rows="3" [(ngModel)]="form.description" [placeholder]="'housekeeping.describeIssue' | t"></textarea>
          </label>
          <label class="hm-checkbox">
            <input type="checkbox" [(ngModel)]="form.createRoomBlock" />
            <span>{{ 'housekeeping.blockRoomFromSale' | t }}</span>
          </label>
          <label>
            <span>{{ 'housekeeping.blockType' | t }}</span>
            <select [(ngModel)]="form.blockType" [disabled]="!form.createRoomBlock">
              <option value="OutOfService">{{ blockTypeLabel('OutOfService') }}</option>
              <option value="OutOfOrder">{{ blockTypeLabel('OutOfOrder') }}</option>
            </select>
          </label>
          <label>
            <span>{{ 'common.from' | t }}</span>
            <input type="date" [(ngModel)]="form.fromDate" [disabled]="!form.createRoomBlock" />
          </label>
          <label>
            <span>{{ 'common.to' | t }}</span>
            <input type="date" [(ngModel)]="form.toDate" [disabled]="!form.createRoomBlock" />
          </label>
        </section>
      </section>

      <section class="hm-board">
        <header>
          <section>
            <h2>{{ 'housekeeping.requests.workQueue' | t }}</h2>
            <span>{{ selectedFilterLabel }}</span>
          </section>
          <section class="hm-board-links">
            <a [routerLink]="['/admin/housekeeping-maintenance/dashboard']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.dashboard.shortTitle' | t }}</a>
            <a [routerLink]="['/admin/housekeeping-maintenance/room-status-board']" [queryParams]="{ hotelId: hotelId, roomId: roomIdFilter }">{{ 'housekeeping.board.shortTitle' | t }}</a>
          </section>
        </header>

        <section class="hm-table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ 'housekeeping.requestNumber' | t }}</th>
                <th>{{ 'housekeeping.room' | t }}</th>
                <th>{{ 'housekeeping.issue' | t }}</th>
                <th>{{ 'housekeeping.priority' | t }}</th>
                <th>{{ 'common.status' | t }}</th>
                <th>{{ 'housekeeping.reported' | t }}</th>
                <th>{{ 'housekeeping.expected' | t }}</th>
                <th>{{ 'housekeeping.assignedTo' | t }}</th>
                <th>{{ 'common.actions' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (request of pagedRows; track request.id) {
                <tr>
                  <td><strong class="hm-request-number">{{ request.requestNumber }}</strong></td>
                  <td><strong>{{ request.roomNumber }}</strong><span>{{ request.roomTypeName }}</span></td>
                  <td><strong>{{ request.issueType }}</strong><span>{{ request.description }}</span></td>
                  <td><span class="hm-priority" [ngClass]="priorityClass(request.priority)">{{ priorityLabel(request.priority) }}</span></td>
                  <td><span class="hm-pill" [ngClass]="statusClass(request.requestStatus)">{{ statusLabel(request.requestStatus) }}</span></td>
                  <td>{{ request.reportedOnUtc | date: 'short' }}</td>
                  <td>{{ request.expectedCompletionOnUtc ? (request.expectedCompletionOnUtc | date: 'short') : '--' }}</td>
                  <td>{{ request.assignedStaffName || '--' }}</td>
                  <td class="hm-actions">
                    <button class="hm-action hm-action-assign" type="button" (click)="assign(request)" [disabled]="request.requestStatus === 'Cancelled'">{{ 'housekeeping.assign' | t }}</button>
                    <button class="hm-action hm-action-start" type="button" (click)="start(request)" [disabled]="request.requestStatus === 'Completed' || request.requestStatus === 'Cancelled'">{{ 'common.start' | t }}</button>
                    <button class="hm-action hm-action-complete" type="button" (click)="complete(request)" [disabled]="request.requestStatus === 'Completed' || request.requestStatus === 'Cancelled'">{{ 'common.complete' | t }}</button>
                    <button class="hm-action hm-action-reopen" type="button" (click)="reopen(request)" [disabled]="request.requestStatus !== 'Completed'">{{ 'housekeeping.reopen' | t }}</button>
                    <button class="hm-action hm-action-cancel" type="button" (click)="cancel(request)" [disabled]="request.requestStatus === 'Cancelled'">{{ 'common.cancel' | t }}</button>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="9" class="hm-empty">{{ loading ? ('housekeeping.loadingRequests' | t) : ('housekeeping.noMaintenanceRequestsFound' | t) }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <section class="hm-request-cards">
          @for (request of pagedRows; track request.id) {
            <article class="hm-request-card">
              <header>
                <section>
                  <strong>{{ request.roomNumber }}</strong>
                  <span>{{ request.requestNumber }} | {{ request.issueType }}</span>
                </section>
                <span class="hm-pill" [ngClass]="statusClass(request.requestStatus)">{{ statusLabel(request.requestStatus) }}</span>
              </header>
              <section class="hm-card-status">
                <span class="hm-priority" [ngClass]="priorityClass(request.priority)">{{ priorityLabel(request.priority) }}</span>
                <span>{{ request.assignedStaffName || ('housekeeping.unassigned' | t) }}</span>
              </section>
              <p>{{ request.description }}</p>
              <section class="hm-card-detail">
                <span>{{ 'master.roomType' | t }}</span>
                <strong>{{ request.roomTypeName }}</strong>
                <span>{{ 'housekeeping.reported' | t }}</span>
                <strong>{{ request.reportedOnUtc | date: 'short' }}</strong>
                <span>{{ 'housekeeping.expected' | t }}</span>
                <strong>{{ request.expectedCompletionOnUtc ? (request.expectedCompletionOnUtc | date: 'short') : '--' }}</strong>
              </section>
              <footer class="hm-actions">
                <button class="hm-action hm-action-assign" type="button" (click)="assign(request)" [disabled]="request.requestStatus === 'Cancelled'">{{ 'housekeeping.assign' | t }}</button>
                <button class="hm-action hm-action-start" type="button" (click)="start(request)" [disabled]="request.requestStatus === 'Completed' || request.requestStatus === 'Cancelled'">{{ 'common.start' | t }}</button>
                <button class="hm-action hm-action-complete" type="button" (click)="complete(request)" [disabled]="request.requestStatus === 'Completed' || request.requestStatus === 'Cancelled'">{{ 'common.complete' | t }}</button>
                <button class="hm-action hm-action-reopen" type="button" (click)="reopen(request)" [disabled]="request.requestStatus !== 'Completed'">{{ 'housekeeping.reopen' | t }}</button>
                <button class="hm-action hm-action-cancel" type="button" (click)="cancel(request)" [disabled]="request.requestStatus === 'Cancelled'">{{ 'common.cancel' | t }}</button>
              </footer>
            </article>
          } @empty {
            <section class="hm-empty">{{ loading ? ('housekeeping.loadingRequests' | t) : ('housekeeping.noMaintenanceRequestsFound' | t) }}</section>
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
    .hm-toolbar { display: grid; grid-template-columns: minmax(280px, 1fr) auto; gap: 10px; align-items: end; min-width: 0; padding: 12px; border: 1px solid #c8d3df; background: #fff; }
    .hm-toolbar label { max-width: 560px; }
    label { display: grid; min-width: 0; gap: 5px; color: #435872; font-size: 12px; font-weight: 900; }
    input, select, textarea { width: 100%; min-width: 0; box-sizing: border-box; border: 1px solid #b9c7d6; background: #fff; color: #10243a; padding: 0 10px; font: inherit; }
    input, select { height: 38px; }
    textarea { min-height: 86px; padding-top: 8px; padding-bottom: 8px; resize: vertical; }
    input:focus, select:focus, textarea:focus { outline: 2px solid #95c3d5; outline-offset: 1px; }
    button, a { min-height: 34px; box-sizing: border-box; border: 1px solid #8fa1b6; background: #fff; color: #102d4e; padding: 7px 10px; font-weight: 900; text-align: center; text-decoration: none; white-space: nowrap; }
    .hm-primary { width: 100%; min-height: 38px; border-color: #0c4a6e; background: #0c4a6e; color: #fff; }
    button:not(:disabled):hover, a:hover { border-color: #0c4a6e; background: #e8f4f8; }
    .hm-primary:not(:disabled):hover { background: #083b58; color: #fff; }
    button:disabled, input:disabled, select:disabled { opacity: .48; cursor: not-allowed; }
    .hm-alert { padding: 12px 14px; border: 1px solid #e4a8a8; background: #fff5f5; color: #8a2626; font-weight: 900; }
    .hm-summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(135px, 1fr)); gap: 10px; min-width: 0; }
    .hm-summary article { min-height: 84px; border-top: 4px solid #64748b; }
    .hm-summary .open { border-top-color: #d97706; }
    .hm-summary .assigned { border-top-color: #0284c7; }
    .hm-summary .active { border-top-color: #2563eb; }
    .hm-summary .done { border-top-color: #15803d; }
    .hm-summary .review { border-top-color: #7c3aed; }
    .hm-summary .urgent { border-top-color: #be123c; }
    .hm-create-panel, .hm-board { min-width: 0; border: 1px solid #c8d3df; background: #fff; }
    .hm-create-panel > header, .hm-board > header { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 13px 14px; border-bottom: 1px solid #d9e2ec; background: #f8fafc; }
    .hm-create-panel h2, .hm-board h2 { margin: 0; color: #173654; font-size: 16px; }
    .hm-create-panel header span, .hm-board header span { color: #64748b; font-size: 12px; font-weight: 800; }
    .hm-create-panel > header .hm-primary { max-width: 180px; }
    .hm-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 10px; align-items: end; min-width: 0; padding: 12px; }
    .hm-description { grid-row: span 2; }
    .hm-checkbox { display: flex; gap: 8px; align-items: center; min-height: 38px; padding: 0 10px; border: 1px solid #d6dee8; background: #f8fafc; }
    .hm-checkbox input { width: 18px; height: 18px; margin: 0; padding: 0; }
    .hm-checkbox span { color: #213a55; }
    .hm-board-links { display: flex; gap: 8px; }
    .hm-board-links a { min-width: 96px; }
    .hm-table-wrap { width: 100%; max-width: 100%; overflow-x: auto; overflow-y: hidden; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .hm-table-wrap::-webkit-scrollbar { height: 10px; }
    .hm-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    table { width: 100%; min-width: max(1180px, 100%); border-collapse: collapse; }
    th, td { padding: 11px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: middle; }
    th { position: sticky; top: 0; z-index: 1; background: #eef3f8; color: #425670; font-size: 12px; font-weight: 900; }
    tbody tr:hover { background: #f8fbfd; }
    td strong { color: #183855; font-weight: 900; }
    td span { display: block; color: #64748b; font-size: 12px; }
    .hm-request-number { color: #082b4f; font-size: 13px; }
    .hm-pill, .hm-priority { display: inline-flex; align-items: center; justify-content: center; min-width: 92px; min-height: 24px; padding: 3px 8px; border: 1px solid #cbd5e1; background: #f8fafc; color: #102033; font-size: 12px; font-weight: 900; }
    .hm-pill.open, .hm-pill.assigned { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-pill.inprogress { border-color: #93c5fd; background: #eff6ff; color: #1d4e89; }
    .hm-pill.completed { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-pill.cancelled { border-color: #cbd5e1; background: #f1f5f9; color: #64748b; }
    .hm-pill.reopened { border-color: #c4b5fd; background: #f5f3ff; color: #5b21b6; }
    .hm-priority.low { border-color: #cbd5e1; background: #f8fafc; color: #475569; }
    .hm-priority.normal { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-priority.high { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-priority.urgent { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-actions { display: grid; grid-template-columns: repeat(3, minmax(76px, 1fr)); gap: 6px; }
    .hm-actions button { width: 100%; min-height: 31px; padding: 6px 8px; }
    .hm-empty { padding: 28px; color: #64748b; text-align: center; font-weight: 900; }
    .hm-request-cards { display: none; }
    @media (max-width: 1500px) {
      .hm-heading { grid-template-columns: 1fr; }
      .hm-description { grid-column: span 2; grid-row: auto; }
    }
    @media (max-width: 991px) {
      :host { display: block; height: auto; }
      .hm-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
    }
    @media (max-width: 900px) {
      .hm-toolbar { grid-template-columns: minmax(240px, 1fr) auto; }
      .hm-form { grid-template-columns: 1fr 1fr; }
      .hm-summary { grid-template-columns: 1fr 1fr; }
      .hm-description { grid-column: 1 / -1; }
      .hm-create-panel > header { align-items: stretch; flex-direction: column; }
      .hm-create-panel > header .hm-primary { max-width: none; }
      .hm-table-wrap { display: none; }
      .hm-request-cards { display: grid; gap: 10px; padding: 12px; }
      .hm-request-card { display: grid; gap: 11px; padding: 12px; border: 1px solid #d4dee9; background: #fff; }
      .hm-request-card header { display: flex; justify-content: space-between; gap: 10px; align-items: flex-start; padding: 0; border: 0; background: transparent; }
      .hm-request-card strong { color: #082b4f; font-size: 18px; }
      .hm-request-card header span:not(.hm-pill) { display: block; margin-top: 3px; color: #66788d; font-size: 12px; font-weight: 800; }
      .hm-request-card p { margin: 0; color: #435872; font-size: 13px; line-height: 1.45; }
      .hm-card-status { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
      .hm-card-status > span:not(.hm-priority) { color: #64748b; font-size: 12px; font-weight: 900; }
      .hm-card-detail { display: grid; grid-template-columns: auto 1fr; gap: 4px 10px; align-items: baseline; }
      .hm-card-detail span { color: #64748b; font-size: 11px; font-weight: 900; text-transform: uppercase; }
      .hm-card-detail strong { color: #173654; font-size: 12px; }
    }
    @media (max-width: 560px) {
      .hm-page { padding: 8px; padding-bottom: 70px; }
      .hm-heading, .hm-toolbar, .hm-form { padding: 12px; }
      .hm-heading h1 { font-size: 20px; }
      .hm-heading-metrics, .hm-toolbar, .hm-form, .hm-summary { grid-template-columns: 1fr; }
      .hm-toolbar label { max-width: none; }
      .hm-board > header { align-items: stretch; flex-direction: column; }
      .hm-board-links { flex-direction: column; }
      .hm-actions { grid-template-columns: 1fr 1fr; }
      .hm-card-detail { grid-template-columns: 1fr; }
    }
  `],
})
export class MaintenanceRequestsPageComponent implements OnInit, OnDestroy {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly service = inject(HousekeepingMaintenanceService);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
  readonly priorities = TASK_PRIORITIES;
  readonly statuses = MAINTENANCE_REQUEST_STATUSES;
  hotels: HotelPropertyListItem[] = [];
  rooms: RoomMaster[] = [];
  hotelId = '';
  roomIdFilter = '';
  issueType = '';
  priority = '';
  requestStatus = '';
  loading = false;
  errorMessage = '';
  rows: MaintenanceRequest[] = [];
  page = 1;
  pageSize = 20;
  form = {
    roomId: '',
    issueType: '',
    priority: 'Normal',
    description: '',
    createRoomBlock: false,
    blockType: 'OutOfService',
    fromDate: new Date().toISOString().slice(0, 10),
    toDate: new Date(Date.now() + 86400000).toISOString().slice(0, 10),
  };

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? this.t('master.selectHotel', 'Select Hotel');
  }

  get selectedRoomLabel() {
    const room = this.rooms.find(item => item.roomId === this.roomIdFilter);
    return room ? `${room.roomNumber} - ${room.roomTypeName}` : this.t('housekeeping.allRooms', 'All Rooms');
  }

  get activeWorkCount() {
    return this.rows.filter(request => ['Open', 'Assigned', 'InProgress', 'Reopened'].includes(request.requestStatus)).length;
  }

  get urgentCount() {
    return this.rows.filter(request => request.priority === 'Urgent').length;
  }

  get requestCards() {
    return [
      { labelKey: 'housekeeping.requestStatus.Open', value: this.countStatus('Open'), tone: 'open' },
      { labelKey: 'housekeeping.requestStatus.Assigned', value: this.countStatus('Assigned'), tone: 'assigned' },
      { labelKey: 'housekeeping.requestStatus.InProgress', value: this.countStatus('InProgress'), tone: 'active' },
      { labelKey: 'housekeeping.requestStatus.Completed', value: this.countStatus('Completed'), tone: 'done' },
      { labelKey: 'housekeeping.requestStatus.Reopened', value: this.countStatus('Reopened'), tone: 'review' },
      { labelKey: 'housekeeping.priority.Urgent', value: this.urgentCount, tone: 'urgent' },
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
      this.issueType && `${this.t('housekeeping.issue', 'Issue')}: ${this.issueType}`,
      this.priority && `${this.t('housekeeping.priority', 'Priority')}: ${this.priorityLabel(this.priority)}`,
      this.requestStatus && `${this.t('common.status', 'Status')}: ${this.statusLabel(this.requestStatus)}`,
    ].filter(Boolean);
    return filters.length ? filters.join(' | ') : this.t('housekeeping.allMaintenanceRequests', 'All maintenance requests');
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

  private loadRooms(loadRequests = false) {
    if (!this.hotelId) return;
    this.roomApi.listRooms(this.hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }).subscribe({
      next: response => {
        this.rooms = response.items ?? [];
        if (this.roomIdFilter && !this.form.roomId) this.form.roomId = this.roomIdFilter;
        this.registerShellFilters();
        if (loadRequests) this.load();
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
    this.service.maintenanceRequests(this.hotelId, {
      roomNumber: this.selectedRoomNumber(this.roomIdFilter),
      issueType: this.issueType,
      priority: this.priority,
      requestStatus: this.requestStatus,
    }).subscribe({
      next: response => { this.rows = response.items ?? []; this.loading = false; },
      error: () => { this.errorMessage = this.t('housekeeping.error.loadRequests', 'Unable to load maintenance requests.'); this.loading = false; },
    });
  }

  create() {
    this.service.createMaintenanceRequest({ hotelId: this.hotelId, ...this.form }).subscribe(() => this.load());
  }

  assign(request: MaintenanceRequest) {
    const assignedTo = window.prompt(this.t('housekeeping.prompt.technicianUserId', 'Technician user id'), request.assignedTo || '');
    if (!assignedTo) return;
    this.service.assignMaintenanceRequest(request.id, { assignedTo, requestRowVersion: request.rowVersion }).subscribe(() => this.load());
  }

  start(request: MaintenanceRequest) { this.service.startMaintenanceRequest(request.id, { requestRowVersion: request.rowVersion }).subscribe(() => this.load()); }
  complete(request: MaintenanceRequest) { this.service.completeMaintenanceRequest(request.id, { requestRowVersion: request.rowVersion }).subscribe(() => this.load()); }
  reopen(request: MaintenanceRequest) { this.service.reopenMaintenanceRequest(request.id, { requestRowVersion: request.rowVersion }).subscribe(() => this.load()); }
  cancel(request: MaintenanceRequest) { this.service.cancelMaintenanceRequest(request.id, { requestRowVersion: request.rowVersion }).subscribe(() => this.load()); }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
  }

  statusClass(status: string) {
    return status.toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  priorityClass(priority: string) {
    return priority.toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  statusLabel(status: string) {
    return this.t(`housekeeping.requestStatus.${status}`, this.splitEnumLabel(status));
  }

  priorityLabel(priority: string) {
    return this.t(`housekeeping.priority.${priority}`, priority);
  }

  blockTypeLabel(type: string) {
    return this.t(`housekeeping.blockType.${type}`, this.splitEnumLabel(type));
  }

  private countStatus(status: string) {
    return this.rows.filter(request => request.requestStatus === status).length;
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
    const config = this.requestsShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private requestsShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'housekeeping-maintenance-requests',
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
          id: 'priority',
          label: this.t('housekeeping.priority', 'Priority'),
          type: 'select',
          options: this.priorityOptions(),
        },
        {
          id: 'requestStatus',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: this.requestStatusOptions(),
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
      priority: this.priority,
      requestStatus: this.requestStatus,
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] || '';
    this.roomIdFilter = values['roomIdFilter'] || '';
    this.form.roomId = this.roomIdFilter;
    this.priority = values['priority'] || '';
    this.requestStatus = values['requestStatus'] || '';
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

  private priorityOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...this.priorities.map(priority => ({ label: this.priorityLabel(priority), value: priority })),
    ];
  }

  private requestStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...this.statuses.map(status => ({ label: this.statusLabel(status), value: status })),
    ];
  }
}
