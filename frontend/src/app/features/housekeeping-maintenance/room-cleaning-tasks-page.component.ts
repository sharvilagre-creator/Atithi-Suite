import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { HotelPropertyListItem } from '../../core/models/hotel-property.model';
import { HOUSEKEEPING_TASK_STATUSES, HOUSEKEEPING_TASK_TYPES, TASK_PRIORITIES, type HousekeepingTask } from '../../core/models/housekeeping-maintenance.model';
import type { RoomMaster } from '../../core/models/room-setup.model';
import { HotelPropertyService } from '../../core/services/hotel-property.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { RoomApiService } from '../../core/services/room-api.service';

@Component({
  selector: 'app-room-cleaning-tasks-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="hm-page">
      <header class="hm-heading">
        <section>
          <p>Housekeeping & Maintenance</p>
          <h1>Room Cleaning Tasks</h1>
          <span>{{ selectedHotelName }} | {{ taskDate || 'All dates' }} | {{ selectedRoomLabel }}</span>
        </section>
        <section class="hm-heading-metrics" aria-label="Task metrics">
          <article>
            <span>Total Tasks</span>
            <strong>{{ rows.length }}</strong>
          </article>
          <article>
            <span>Active Work</span>
            <strong>{{ activeWorkCount }}</strong>
          </article>
          <article>
            <span>Needs Review</span>
            <strong>{{ reviewCount }}</strong>
          </article>
        </section>
      </header>

      @if (errorMessage) {
        <section class="hm-alert">{{ errorMessage }}</section>
      }

      <section class="hm-toolbar">
        <label>
          <span>Hotel</span>
          <select [ngModel]="hotelId" (ngModelChange)="changeHotel($event)">
            <option value="">Select Hotel</option>
            @for (hotel of hotels; track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label>
          <span>Room</span>
          <select [(ngModel)]="roomId">
            <option value="">All Rooms</option>
            @for (room of rooms; track room.roomId) {
              <option [value]="room.roomId">{{ room.roomNumber }} - {{ room.roomTypeName }}</option>
            }
          </select>
        </label>
        <label>
          <span>Task Date</span>
          <input type="date" [(ngModel)]="taskDate" />
        </label>
        <label>
          <span>Task Type</span>
          <select [(ngModel)]="taskType">
            <option value="">All</option>
            @for (type of taskTypes; track type) { <option [value]="type">{{ taskTypeLabel(type) }}</option> }
          </select>
        </label>
        <label>
          <span>Status</span>
          <select [(ngModel)]="taskStatus">
            <option value="">All</option>
            @for (status of taskStatuses; track status) { <option [value]="status">{{ statusLabel(status) }}</option> }
          </select>
        </label>
        <label>
          <span>Priority</span>
          <select [(ngModel)]="priority">
            <option value="">All</option>
            @for (item of priorities; track item) { <option [value]="item">{{ item }}</option> }
          </select>
        </label>
        <label>
          <span>Search</span>
          <input [(ngModel)]="search" placeholder="Room or task" />
        </label>
        <button class="hm-primary" type="button" (click)="load()" [disabled]="!hotelId || loading">
          {{ loading ? 'Searching' : 'Search' }}
        </button>
      </section>

      <section class="hm-summary">
        @for (card of taskCards; track card.label) {
          <article [ngClass]="card.tone">
            <span>{{ card.label }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="hm-board">
        <header>
          <section>
            <h2>Cleaning Work Queue</h2>
            <span>{{ selectedFilterLabel }}</span>
          </section>
          <section class="hm-board-links">
            <a [routerLink]="['/admin/housekeeping-maintenance/dashboard']" [queryParams]="{ hotelId: hotelId }">Dashboard</a>
            <a [routerLink]="['/admin/housekeeping-maintenance/room-status-board']" [queryParams]="{ hotelId: hotelId }">Board</a>
          </section>
        </header>

        <section class="hm-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Task Number</th>
                <th>Room</th>
                <th>Type</th>
                <th>Priority</th>
                <th>Assigned To</th>
                <th>Status</th>
                <th>Scheduled</th>
                <th>Started</th>
                <th>Completed</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (task of rows; track task.id) {
                <tr>
                  <td><strong class="hm-task-number">{{ task.taskNumber }}</strong></td>
                  <td><strong>{{ task.roomNumber }}</strong><span>{{ task.roomTypeName }}</span></td>
                  <td>{{ taskTypeLabel(task.taskType) }}</td>
                  <td><span class="hm-priority" [ngClass]="priorityClass(task.priority)">{{ task.priority }}</span></td>
                  <td>{{ task.assignedStaffName || '--' }}</td>
                  <td><span class="hm-pill" [ngClass]="statusClass(task.taskStatus)">{{ statusLabel(task.taskStatus) }}</span></td>
                  <td>{{ task.scheduledDate || '--' }}</td>
                  <td>{{ task.startedOnUtc | date: 'short' }}</td>
                  <td>{{ task.completedOnUtc | date: 'short' }}</td>
                  <td class="hm-actions">
                    <button type="button" (click)="assign(task)" [disabled]="task.taskStatus === 'Cancelled'">Assign</button>
                    <button type="button" (click)="start(task)" [disabled]="!task.actions.canStartCleaning">Start</button>
                    <button type="button" (click)="complete(task)" [disabled]="!task.actions.canMarkClean">Complete</button>
                    <button type="button" (click)="inspect(task)" [disabled]="!task.actions.canInspect">Inspect</button>
                    <button type="button" (click)="fail(task)" [disabled]="!task.actions.canFailInspection">Fail</button>
                    <button type="button" (click)="cancel(task)" [disabled]="task.taskStatus === 'Cancelled'">Cancel</button>
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="10" class="hm-empty">{{ loading ? 'Loading tasks...' : 'No cleaning tasks found.' }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <section class="hm-task-cards">
          @for (task of rows; track task.id) {
            <article class="hm-task-card">
              <header>
                <section>
                  <strong>{{ task.roomNumber }}</strong>
                  <span>{{ task.taskNumber }}</span>
                </section>
                <span class="hm-pill" [ngClass]="statusClass(task.taskStatus)">{{ statusLabel(task.taskStatus) }}</span>
              </header>
              <section class="hm-card-status">
                <span>{{ taskTypeLabel(task.taskType) }}</span>
                <span class="hm-priority" [ngClass]="priorityClass(task.priority)">{{ task.priority }}</span>
                <span>{{ task.assignedStaffName || 'Unassigned' }}</span>
              </section>
              <section class="hm-card-detail">
                <span>Room Type</span>
                <strong>{{ task.roomTypeName }}</strong>
                <span>Scheduled</span>
                <strong>{{ task.scheduledDate || '--' }}</strong>
                <span>Started</span>
                <strong>{{ task.startedOnUtc ? (task.startedOnUtc | date: 'short') : '--' }}</strong>
              </section>
              <footer class="hm-actions">
                <button type="button" (click)="assign(task)" [disabled]="task.taskStatus === 'Cancelled'">Assign</button>
                <button type="button" (click)="start(task)" [disabled]="!task.actions.canStartCleaning">Start</button>
                <button type="button" (click)="complete(task)" [disabled]="!task.actions.canMarkClean">Complete</button>
                <button type="button" (click)="inspect(task)" [disabled]="!task.actions.canInspect">Inspect</button>
                <button type="button" (click)="fail(task)" [disabled]="!task.actions.canFailInspection">Fail</button>
                <button type="button" (click)="cancel(task)" [disabled]="task.taskStatus === 'Cancelled'">Cancel</button>
              </footer>
            </article>
          } @empty {
            <section class="hm-empty">{{ loading ? 'Loading tasks...' : 'No cleaning tasks found.' }}</section>
          }
        </section>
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
    .hm-summary .pending { border-top-color: #d97706; }
    .hm-summary .active { border-top-color: #0284c7; }
    .hm-summary .review { border-top-color: #7c3aed; }
    .hm-summary .done { border-top-color: #15803d; }
    .hm-summary .failed { border-top-color: #b91c1c; }
    .hm-summary .urgent { border-top-color: #be123c; }
    .hm-board { display: grid; grid-template-rows: auto minmax(0, 1fr); min-width: 0; min-height: 0; border: 1px solid #c8d3df; background: #fff; }
    .hm-board > header { display: flex; justify-content: space-between; gap: 12px; align-items: center; padding: 13px 14px; border-bottom: 1px solid #d9e2ec; background: #f8fafc; }
    .hm-board h2 { margin: 0; color: #173654; font-size: 16px; }
    .hm-board header span { color: #64748b; font-size: 12px; font-weight: 800; }
    .hm-board-links { display: flex; gap: 8px; }
    .hm-board-links a { min-width: 96px; }
    .hm-table-wrap { width: 100%; max-width: 100%; max-height: min(58vh, 620px); overflow: auto; -webkit-overflow-scrolling: touch; scrollbar-color: #91a5b9 #e6edf4; scrollbar-width: thin; }
    .hm-table-wrap::-webkit-scrollbar { width: 10px; height: 10px; }
    .hm-table-wrap::-webkit-scrollbar-track { background: #e6edf4; }
    .hm-table-wrap::-webkit-scrollbar-thumb { border: 2px solid #e6edf4; border-radius: 999px; background: #91a5b9; }
    table { width: 100%; min-width: max(1160px, 100%); border-collapse: collapse; }
    th, td { padding: 11px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: middle; }
    th { position: sticky; top: 0; z-index: 1; background: #eef3f8; color: #425670; font-size: 12px; font-weight: 900; }
    tbody tr:hover { background: #f8fbfd; }
    td strong { color: #183855; font-weight: 900; }
    td span { display: block; color: #64748b; font-size: 12px; }
    .hm-task-number { color: #082b4f; font-size: 13px; }
    .hm-pill, .hm-priority { display: inline-flex; align-items: center; justify-content: center; min-width: 92px; min-height: 24px; padding: 3px 8px; border: 1px solid #cbd5e1; background: #f8fafc; color: #102033; font-size: 12px; font-weight: 900; }
    .hm-pill.pending, .hm-pill.assigned { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-pill.inprogress { border-color: #93c5fd; background: #eff6ff; color: #1d4e89; }
    .hm-pill.inspectionpending { border-color: #c4b5fd; background: #f5f3ff; color: #5b21b6; }
    .hm-pill.completed, .hm-pill.inspected { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-pill.failedinspection { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-pill.cancelled { border-color: #cbd5e1; background: #f1f5f9; color: #64748b; }
    .hm-priority.low { border-color: #cbd5e1; background: #f8fafc; color: #475569; }
    .hm-priority.normal { border-color: #9fd0b1; background: #effaf3; color: #116235; }
    .hm-priority.high { border-color: #f1c27d; background: #fff7e8; color: #8a4d00; }
    .hm-priority.urgent { border-color: #eba8a8; background: #fff1f1; color: #982323; }
    .hm-actions { display: grid; grid-template-columns: repeat(3, minmax(76px, 1fr)); gap: 6px; }
    .hm-actions button { width: 100%; min-height: 31px; padding: 6px 8px; }
    .hm-empty { padding: 28px; color: #64748b; text-align: center; font-weight: 900; }
    .hm-task-cards { display: none; }
    @media (max-width: 1500px) {
      .hm-heading { grid-template-columns: 1fr; }
    }
    @media (max-width: 1360px) {
      .hm-summary { grid-template-columns: repeat(3, minmax(150px, 1fr)); }
    }
    @media (max-width: 900px) {
      .hm-toolbar { grid-template-columns: 1fr 1fr; }
      .hm-summary { grid-template-columns: 1fr 1fr; }
      .hm-table-wrap { display: none; }
      .hm-task-cards { display: grid; gap: 10px; padding: 12px; padding-bottom: 20px; }
      .hm-task-card { display: grid; gap: 11px; padding: 12px; border: 1px solid #d4dee9; background: #fff; }
      .hm-task-card header { display: flex; justify-content: space-between; gap: 10px; align-items: flex-start; padding: 0; border: 0; background: transparent; }
      .hm-task-card strong { color: #082b4f; font-size: 18px; }
      .hm-task-card header span:not(.hm-pill) { display: block; margin-top: 3px; color: #66788d; font-size: 12px; font-weight: 800; }
      .hm-card-status { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
      .hm-card-status > span:not(.hm-priority) { color: #64748b; font-size: 12px; font-weight: 900; }
      .hm-card-detail { display: grid; grid-template-columns: auto 1fr; gap: 4px 10px; align-items: baseline; }
      .hm-card-detail span { color: #64748b; font-size: 11px; font-weight: 900; text-transform: uppercase; }
      .hm-card-detail strong { color: #173654; font-size: 12px; }
    }
    @media (max-width: 991px) {
      :host { display: block; height: auto; }
      .hm-page { height: auto; min-height: calc(100vh - 60px); overflow: visible; }
    }
    @media (max-width: 560px) {
      .hm-page { padding: 8px; padding-bottom: 70px; }
      .hm-heading, .hm-toolbar { padding: 12px; }
      .hm-heading h1 { font-size: 20px; }
      .hm-heading-metrics, .hm-toolbar, .hm-summary { grid-template-columns: 1fr; }
      .hm-board > header { align-items: stretch; flex-direction: column; }
      .hm-board-links { flex-direction: column; }
      .hm-actions { grid-template-columns: 1fr 1fr; }
      .hm-card-detail { grid-template-columns: 1fr; }
    }
  `],
})
export class RoomCleaningTasksPageComponent implements OnInit {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly service = inject(HousekeepingMaintenanceService);
  private readonly route = inject(ActivatedRoute);
  readonly taskTypes = HOUSEKEEPING_TASK_TYPES;
  readonly taskStatuses = HOUSEKEEPING_TASK_STATUSES;
  readonly priorities = TASK_PRIORITIES;
  hotels: HotelPropertyListItem[] = [];
  rooms: RoomMaster[] = [];
  hotelId = '';
  roomId = '';
  taskDate = new Date().toISOString().slice(0, 10);
  taskType = '';
  taskStatus = '';
  priority = '';
  search = '';
  loading = false;
  errorMessage = '';
  rows: HousekeepingTask[] = [];

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? 'Select a hotel';
  }

  get selectedRoomLabel() {
    const room = this.rooms.find(item => item.roomId === this.roomId);
    return room ? `${room.roomNumber} - ${room.roomTypeName}` : 'All rooms';
  }

  get activeWorkCount() {
    return this.rows.filter(task => ['Assigned', 'InProgress'].includes(task.taskStatus)).length;
  }

  get reviewCount() {
    return this.rows.filter(task => ['InspectionPending', 'FailedInspection'].includes(task.taskStatus)).length;
  }

  get taskCards() {
    return [
      { label: 'Pending', value: this.countStatus('Pending') + this.countStatus('Assigned'), tone: 'pending' },
      { label: 'In Progress', value: this.countStatus('InProgress'), tone: 'active' },
      { label: 'Inspection Due', value: this.countStatus('InspectionPending'), tone: 'review' },
      { label: 'Completed', value: this.countStatus('Completed') + this.countStatus('Inspected'), tone: 'done' },
      { label: 'Failed Inspection', value: this.countStatus('FailedInspection'), tone: 'failed' },
      { label: 'Urgent', value: this.rows.filter(task => task.priority === 'Urgent').length, tone: 'urgent' },
    ];
  }

  get selectedFilterLabel() {
    const filters = [
      this.taskType && `Type: ${this.taskTypeLabel(this.taskType)}`,
      this.taskStatus && `Status: ${this.statusLabel(this.taskStatus)}`,
      this.priority && `Priority: ${this.priority}`,
      this.roomId && `Room: ${this.selectedRoomLabel}`,
      this.search && `Search: ${this.search}`,
    ].filter(Boolean);
    return filters.length ? filters.join(' | ') : 'All cleaning tasks';
  }

  ngOnInit() {
    this.hotelId = this.route.snapshot.queryParamMap.get('hotelId') ?? '';
    this.roomId = this.route.snapshot.queryParamMap.get('roomId') ?? '';
    this.loadHotels();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.roomId = '';
    this.rooms = [];
    if (hotelId) {
      this.loadRooms();
      this.load();
    }
  }

  private loadHotels() {
    this.hotelsApi.listHotels({ page: 1, size: 500, status: 'Active', sort: 'hotelName:asc' }).subscribe({
      next: response => {
        this.hotels = response.items ?? [];
        if (!this.hotelId && this.hotels.length > 0) {
          this.hotelId = this.hotels.find(hotel => hotel.isDefaultHotel)?.hotelId ?? this.hotels[0].hotelId;
        }
        if (this.hotelId) {
          this.loadRooms(true);
        }
      },
      error: () => {
        this.errorMessage = 'Unable to load hotels.';
      },
    });
  }

  private loadRooms(loadTasks = false) {
    if (!this.hotelId) return;
    this.roomApi.listRooms(this.hotelId, { page: 1, size: 500, sort: 'displayOrder:asc' }).subscribe({
      next: response => {
        this.rooms = response.items ?? [];
        if (loadTasks) this.load();
      },
      error: () => {
        this.errorMessage = 'Unable to load rooms.';
      },
    });
  }

  private selectedRoomNumber() {
    return this.rooms.find(room => room.roomId === this.roomId)?.roomNumber ?? '';
  }

  load() {
    if (!this.hotelId) return;
    this.loading = true;
    this.errorMessage = '';
    this.service.tasks(this.hotelId, {
      taskDate: this.taskDate,
      taskType: this.taskType,
      taskStatus: this.taskStatus,
      priority: this.priority,
      search: this.selectedRoomNumber() || this.search,
    }).subscribe({
      next: response => {
        this.rows = response.items ?? [];
        this.loading = false;
      },
      error: () => {
        this.errorMessage = 'Unable to load cleaning tasks.';
        this.loading = false;
      },
    });
  }

  assign(task: HousekeepingTask) {
    const assignedTo = window.prompt('Assign staff user id', task.assignedTo || '');
    if (!assignedTo) return;
    this.service.assignTask(task.id, { assignedTo, taskRowVersion: task.rowVersion }).subscribe(() => this.load());
  }

  start(task: HousekeepingTask) { this.service.startTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }
  complete(task: HousekeepingTask) { this.service.completeTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }
  inspect(task: HousekeepingTask) { this.service.inspectTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }
  cancel(task: HousekeepingTask) { this.service.cancelTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }

  fail(task: HousekeepingTask) {
    const failureReason = window.prompt('Failure reason', task.failureReason || '');
    if (!failureReason) return;
    this.service.failInspection(task.id, { taskRowVersion: task.rowVersion, failureReason, createReCleaningTask: true }).subscribe(() => this.load());
  }

  statusClass(status: string) {
    return status.toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  priorityClass(priority: string) {
    return priority.toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  statusLabel(status: string) {
    return status.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  taskTypeLabel(type: string) {
    return type.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  private countStatus(status: string) {
    return this.rows.filter(task => task.taskStatus === status).length;
  }
}
