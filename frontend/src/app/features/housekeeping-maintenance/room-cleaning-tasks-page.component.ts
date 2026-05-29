import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import type { HotelPropertyListItem } from '../../core/models/hotel-property.model';
import {
  HOUSEKEEPING_TASK_STATUSES,
  HOUSEKEEPING_TASK_TYPES,
  TASK_PRIORITIES,
  type HousekeepingStaffWorkload,
  type HousekeepingTask,
} from '../../core/models/housekeeping-maintenance.model';
import type { RoomMaster } from '../../core/models/room-setup.model';
import { AuthService } from '../../core/auth/auth.service';
import { HotelPropertyService } from '../../core/services/hotel-property.service';
import { HousekeepingMaintenanceService } from '../../core/services/housekeeping-maintenance.service';
import { RoomApiService } from '../../core/services/room-api.service';
import { TranslationService } from '../../core/services/translation.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-room-cleaning-tasks-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, AmenityPagerComponent],
  template: `
    <section class="hm-page">
      <header class="hm-heading">
        <section>
          <p>{{ 'housekeeping.module' | t }}</p>
          <h1>{{ 'housekeeping.tasks.title' | t }}</h1>
          <span>{{ selectedHotelName }} | {{ taskDate || ('housekeeping.allDates' | t) }} | {{ selectedRoomLabel }}</span>
        </section>
        <section class="hm-heading-metrics" [attr.aria-label]="'housekeeping.tasks.metrics' | t">
          <article>
            <span>{{ 'housekeeping.totalTasks' | t }}</span>
            <strong>{{ rows.length }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.activeWork' | t }}</span>
            <strong>{{ activeWorkCount }}</strong>
          </article>
          <article>
            <span>{{ 'housekeeping.needsReview' | t }}</span>
            <strong>{{ reviewCount }}</strong>
          </article>
        </section>
      </header>

      @if (errorMessage) {
        <section class="hm-alert">{{ errorMessage }}</section>
      }

      <section class="hm-toolbar">
        <label>
          <span>{{ 'master.hotel' | t }}</span>
          <select [ngModel]="hotelId" (ngModelChange)="changeHotel($event)">
            <option value="">{{ 'master.selectHotel' | t }}</option>
            @for (hotel of hotels; track hotel.hotelId) {
              <option [value]="hotel.hotelId">{{ hotel.hotelName }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ 'housekeeping.room' | t }}</span>
          <select [(ngModel)]="roomId">
            <option value="">{{ 'housekeeping.allRooms' | t }}</option>
            @for (room of rooms; track room.roomId) {
              <option [value]="room.roomId">{{ room.roomNumber }} - {{ room.roomTypeName }}</option>
            }
          </select>
        </label>
        <label>
          <span>{{ 'housekeeping.taskDate' | t }}</span>
          <input type="date" [(ngModel)]="taskDate" [disabled]="overdueOnly" />
        </label>
        <label>
          <span>{{ 'housekeeping.taskType' | t }}</span>
          <select [(ngModel)]="taskType">
            <option value="">{{ 'common.all' | t }}</option>
            @for (type of taskTypes; track type) { <option [value]="type">{{ taskTypeLabel(type) }}</option> }
          </select>
        </label>
        <label>
          <span>{{ 'common.status' | t }}</span>
          <select [(ngModel)]="taskStatus">
            <option value="">{{ 'common.all' | t }}</option>
            @for (status of taskStatuses; track status) { <option [value]="status">{{ statusLabel(status) }}</option> }
          </select>
        </label>
        <label>
          <span>{{ 'housekeeping.priority' | t }}</span>
          <select [(ngModel)]="priority">
            <option value="">{{ 'common.all' | t }}</option>
            @for (item of priorities; track item) { <option [value]="item">{{ priorityLabel(item) }}</option> }
          </select>
        </label>
        <label>
          <span>{{ 'common.search' | t }}</span>
          <input [(ngModel)]="search" [placeholder]="'housekeeping.searchRoomOrTask' | t" />
        </label>
        <label class="hm-checkbox">
          <span>{{ 'housekeeping.overdueOnly' | t }}</span>
          <input type="checkbox" [ngModel]="overdueOnly" (ngModelChange)="setOverdueOnly($event)" />
        </label>
        <button class="hm-primary" type="button" (click)="applyFilters()" [disabled]="!hotelId || loading">
          {{ loading ? ('common.searching' | t) : ('common.search' | t) }}
        </button>
      </section>

      <section class="hm-summary">
        @for (card of taskCards; track card.labelKey) {
          <article [ngClass]="card.tone">
            <span>{{ card.labelKey | t }}</span>
            <strong>{{ card.value }}</strong>
          </article>
        }
      </section>

      <section class="hm-board">
        <header>
          <section>
            <h2>{{ 'housekeeping.tasks.workQueue' | t }}</h2>
            <span>{{ selectedFilterLabel }}</span>
          </section>
          <section class="hm-board-links">
            <a [routerLink]="['/admin/housekeeping-maintenance/dashboard']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.dashboard.shortTitle' | t }}</a>
            <a [routerLink]="['/admin/housekeeping-maintenance/room-status-board']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.board.shortTitle' | t }}</a>
          </section>
        </header>

        <section class="hm-table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ 'housekeeping.taskNumber' | t }}</th>
                <th>{{ 'housekeeping.room' | t }}</th>
                <th>{{ 'housekeeping.type' | t }}</th>
                <th>{{ 'housekeeping.priority' | t }}</th>
                <th>{{ 'housekeeping.assignedTo' | t }}</th>
                <th>{{ 'common.status' | t }}</th>
                <th>{{ 'housekeeping.scheduled' | t }}</th>
                <th>{{ 'housekeeping.started' | t }}</th>
                <th>{{ 'housekeeping.completed' | t }}</th>
                <th>{{ 'common.actions' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (task of pagedRows; track task.id) {
                <tr>
                  <td><strong class="hm-task-number">{{ task.taskNumber }}</strong></td>
                  <td><strong>{{ task.roomNumber }}</strong><span>{{ task.roomTypeName }}</span></td>
                  <td>{{ taskTypeLabel(task.taskType) }}</td>
                  <td><span class="hm-priority" [ngClass]="priorityClass(task.priority)">{{ priorityLabel(task.priority) }}</span></td>
                  <td>{{ task.assignedStaffName || '--' }}</td>
                  <td><span class="hm-pill" [ngClass]="statusClass(task.taskStatus)">{{ statusLabel(task.taskStatus) }}</span></td>
                  <td>{{ task.scheduledDate || '--' }}</td>
                  <td>{{ task.startedOnUtc | date: 'short' }}</td>
                  <td>{{ task.completedOnUtc | date: 'short' }}</td>
                  <td class="hm-actions">
                    @if (canAssignTasks) {
                      <button class="hm-action hm-action-assign" type="button" (click)="assign(task)" [disabled]="task.taskStatus === 'Cancelled'">{{ 'housekeeping.assign' | t }}</button>
                    }
                    <button class="hm-action hm-action-start" type="button" (click)="start(task)" [disabled]="!task.actions.canStartCleaning">{{ 'common.start' | t }}</button>
                    <button class="hm-action hm-action-complete" type="button" (click)="complete(task)" [disabled]="!task.actions.canMarkClean">{{ 'common.complete' | t }}</button>
                    @if (canInspectTasks) {
                      <button class="hm-action hm-action-inspect" type="button" (click)="inspect(task)" [disabled]="!task.actions.canInspect">{{ 'housekeeping.inspect' | t }}</button>
                    }
                    @if (canFailInspectionTasks) {
                      <button class="hm-action hm-action-fail" type="button" (click)="fail(task)" [disabled]="!task.actions.canFailInspection">{{ 'housekeeping.fail' | t }}</button>
                    }
                    @if (canCancelTasks) {
                      <button class="hm-action hm-action-cancel" type="button" (click)="cancel(task)" [disabled]="task.taskStatus === 'Cancelled'">{{ 'common.cancel' | t }}</button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="10" class="hm-empty">{{ loading ? ('housekeeping.loadingTasks' | t) : ('housekeeping.noCleaningTasksFound' | t) }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <section class="hm-task-cards">
          @for (task of pagedRows; track task.id) {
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
                <span class="hm-priority" [ngClass]="priorityClass(task.priority)">{{ priorityLabel(task.priority) }}</span>
                <span>{{ task.assignedStaffName || ('housekeeping.unassigned' | t) }}</span>
              </section>
              <section class="hm-card-detail">
                <span>{{ 'master.roomType' | t }}</span>
                <strong>{{ task.roomTypeName }}</strong>
                <span>{{ 'housekeeping.scheduled' | t }}</span>
                <strong>{{ task.scheduledDate || '--' }}</strong>
                <span>{{ 'housekeeping.started' | t }}</span>
                <strong>{{ task.startedOnUtc ? (task.startedOnUtc | date: 'short') : '--' }}</strong>
              </section>
              <footer class="hm-actions">
                @if (canAssignTasks) {
                  <button class="hm-action hm-action-assign" type="button" (click)="assign(task)" [disabled]="task.taskStatus === 'Cancelled'">{{ 'housekeeping.assign' | t }}</button>
                }
                <button class="hm-action hm-action-start" type="button" (click)="start(task)" [disabled]="!task.actions.canStartCleaning">{{ 'common.start' | t }}</button>
                <button class="hm-action hm-action-complete" type="button" (click)="complete(task)" [disabled]="!task.actions.canMarkClean">{{ 'common.complete' | t }}</button>
                @if (canInspectTasks) {
                  <button class="hm-action hm-action-inspect" type="button" (click)="inspect(task)" [disabled]="!task.actions.canInspect">{{ 'housekeeping.inspect' | t }}</button>
                }
                @if (canFailInspectionTasks) {
                  <button class="hm-action hm-action-fail" type="button" (click)="fail(task)" [disabled]="!task.actions.canFailInspection">{{ 'housekeeping.fail' | t }}</button>
                }
                @if (canCancelTasks) {
                  <button class="hm-action hm-action-cancel" type="button" (click)="cancel(task)" [disabled]="task.taskStatus === 'Cancelled'">{{ 'common.cancel' | t }}</button>
                }
              </footer>
            </article>
          } @empty {
            <section class="hm-empty">{{ loading ? ('housekeeping.loadingTasks' | t) : ('housekeeping.noCleaningTasksFound' | t) }}</section>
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

      @if (assignDialogTask) {
        <section class="hm-dialog-backdrop" (click)="closeAssignDialog()">
          <article
            class="hm-dialog"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="t('housekeeping.assignStaff', 'Assign Staff')"
            (click)="$event.stopPropagation()"
          >
            <header>
              <section>
                <span>{{ t('housekeeping.tasks.assignDialogEyebrow', 'Room Cleaning Task') }}</span>
                <h2>{{ t('housekeeping.assignStaff', 'Assign Staff') }}</h2>
                <p>{{ assignDialogTask.taskNumber }} | {{ assignDialogTask.roomNumber }} - {{ assignDialogTask.roomTypeName }}</p>
              </section>
              <button class="hm-dialog-close" type="button" (click)="closeAssignDialog()" [disabled]="assignSaving" aria-label="Close">x</button>
            </header>

            @if (staffError) {
              <section class="hm-alert hm-dialog-alert">{{ staffError }}</section>
            }

            <label class="hm-field">
              <span>{{ t('housekeeping.staffUser', 'Staff User') }} <b>*</b></span>
              <select [(ngModel)]="assignSelectedUserId" [disabled]="staffWorkloadLoading || assignSaving">
                <option value="">{{ staffWorkloadLoading ? t('common.loading', 'Loading...') : t('housekeeping.selectStaff', 'Select staff') }}</option>
                @for (user of assignStaffOptions; track user.staffUserId) {
                  <option [value]="user.staffUserId">{{ staffUserOptionLabel(user) }}</option>
                }
              </select>
            </label>

            @if (selectedAssignStaff) {
              <section class="hm-selected-staff hm-selected-staff-workload">
                <section class="hm-selected-staff-main">
                  <section>
                    <strong>{{ staffDisplayName(selectedAssignStaff) }}</strong>
                    <span>{{ staffMeta(selectedAssignStaff) }}</span>
                  </section>
                  <span class="hm-load-badge" [ngClass]="workloadTone(assignSelectedUserId)">
                    {{ selectedAssignWorkload.activeTasks }} {{ t('housekeeping.activeShort', 'active') }}
                  </span>
                </section>
                <section class="hm-workload-metrics">
                  <article>
                    <span>{{ t('housekeeping.bucket.rooms', 'Rooms') }}</span>
                    <strong>{{ selectedAssignWorkload.roomCount }}</strong>
                  </article>
                  <article>
                    <span>{{ t('housekeeping.bucket.inProgress', 'In Progress') }}</span>
                    <strong>{{ selectedAssignWorkload.inProgressTasks }}</strong>
                  </article>
                  <article>
                    <span>{{ t('housekeeping.bucket.review', 'Review') }}</span>
                    <strong>{{ selectedAssignWorkload.inspectionPendingTasks + selectedAssignWorkload.failedInspectionTasks }}</strong>
                  </article>
                  <article>
                    <span>{{ t('housekeeping.bucket.urgent', 'Urgent') }}</span>
                    <strong>{{ selectedAssignWorkload.urgentTasks }}</strong>
                  </article>
                </section>
                <p class="hm-workload-note" [ngClass]="workloadTone(assignSelectedUserId)">{{ selectedWorkloadHint }}</p>
              </section>
            }

            <section class="hm-workload-panel">
              <header>
                <section>
                  <strong>{{ t('housekeeping.teamBucket', 'Team Bucket') }}</strong>
                  <span>{{ assignWorkloadDateLabel }}</span>
                </section>
                @if (staffWorkloadLoading) {
                  <span>{{ t('common.loading', 'Loading...') }}</span>
                }
              </header>
              @if (staffWorkloadError) {
                <section class="hm-dialog-inline-alert">{{ staffWorkloadError }}</section>
              }
              <section class="hm-workload-list">
                @for (user of assignStaffOptions; track user.staffUserId) {
                  <button
                    type="button"
                    class="hm-workload-row"
                    [class.active]="assignSelectedUserId === user.staffUserId"
                    (click)="selectAssignStaff(user.staffUserId)"
                    [disabled]="assignSaving"
                  >
                    <span>
                      <strong>{{ staffDisplayName(user) }}</strong>
                      <small>{{ staffMeta(user) }}</small>
                    </span>
                    <span class="hm-workload-row-count">
                      <b [ngClass]="workloadTone(user.staffUserId)">{{ workloadFor(user.staffUserId).activeTasks }}</b>
                      <small>{{ workloadFor(user.staffUserId).roomCount }} {{ t('housekeeping.bucket.roomsLower', 'rooms') }}</small>
                    </span>
                  </button>
                }
              </section>
            </section>

            <label class="hm-field">
              <span>{{ t('housekeeping.remarks', 'Remarks') }}</span>
              <textarea
                [(ngModel)]="assignRemarks"
                [disabled]="assignSaving"
                rows="3"
                [placeholder]="t('housekeeping.assignRemarksPlaceholder', 'Optional assignment note')"
              ></textarea>
            </label>

            <footer class="hm-dialog-actions">
              <button class="hm-action hm-action-cancel" type="button" (click)="closeAssignDialog()" [disabled]="assignSaving">
                {{ 'common.cancel' | t }}
              </button>
              <button class="hm-action hm-action-assign" type="button" (click)="submitAssign()" [disabled]="assignSaving || staffWorkloadLoading || !assignSelectedUserId">
                {{ assignSaving ? t('common.saving', 'Saving...') : t('housekeeping.assign', 'Assign') }}
              </button>
            </footer>
          </article>
        </section>
      }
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
    .hm-checkbox { display: flex; min-height: 38px; align-items: center; gap: 9px; align-self: end; }
    .hm-checkbox input { width: 18px; height: 18px; min-width: 18px; padding: 0; accent-color: #0c4a6e; }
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
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);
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
  overdueOnly = false;
  loading = false;
  errorMessage = '';
  rows: HousekeepingTask[] = [];
  page = 1;
  pageSize = 20;
  staffError = '';
  staffWorkloadLoading = false;
  staffWorkloadError = '';
  staffWorkloads: HousekeepingStaffWorkload[] = [];
  staffWorkloadByUserId = new Map<string, HousekeepingStaffWorkload>();
  assignDialogTask: HousekeepingTask | null = null;
  assignSelectedUserId = '';
  assignRemarks = '';
  assignSaving = false;

  get selectedHotelName() {
    return this.hotels.find(hotel => hotel.hotelId === this.hotelId)?.hotelName ?? this.t('master.selectHotel', 'Select Hotel');
  }

  get selectedRoomLabel() {
    const room = this.rooms.find(item => item.roomId === this.roomId);
    return room ? `${room.roomNumber} - ${room.roomTypeName}` : this.t('housekeeping.allRooms', 'All Rooms');
  }

  get activeWorkCount() {
    return this.rows.filter(task => ['Assigned', 'InProgress'].includes(task.taskStatus)).length;
  }

  get reviewCount() {
    return this.rows.filter(task => ['InspectionPending', 'FailedInspection'].includes(task.taskStatus)).length;
  }

  get taskCards() {
    return [
      { labelKey: 'housekeeping.taskStatus.Pending', value: this.countStatus('Pending') + this.countStatus('Assigned'), tone: 'pending' },
      { labelKey: 'housekeeping.taskStatus.InProgress', value: this.countStatus('InProgress'), tone: 'active' },
      { labelKey: 'housekeeping.inspectionDue', value: this.countStatus('InspectionPending'), tone: 'review' },
      { labelKey: 'housekeeping.taskStatus.Completed', value: this.countStatus('Completed') + this.countStatus('Inspected'), tone: 'done' },
      { labelKey: 'housekeeping.taskStatus.FailedInspection', value: this.countStatus('FailedInspection'), tone: 'failed' },
      { labelKey: 'housekeeping.priority.Urgent', value: this.rows.filter(task => task.priority === 'Urgent').length, tone: 'urgent' },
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
      this.myTasksOnly && this.t('housekeeping.myAssignedTasks', 'My assigned tasks'),
      this.taskType && `${this.t('housekeeping.type', 'Type')}: ${this.taskTypeLabel(this.taskType)}`,
      this.taskStatus && `${this.t('common.status', 'Status')}: ${this.statusLabel(this.taskStatus)}`,
      this.priority && `${this.t('housekeeping.priority', 'Priority')}: ${this.priorityLabel(this.priority)}`,
      this.roomId && `${this.t('housekeeping.room', 'Room')}: ${this.selectedRoomLabel}`,
      this.search && `${this.t('common.search', 'Search')}: ${this.search}`,
      this.overdueOnly && this.t('housekeeping.overdueOnly', 'Overdue only'),
    ].filter(Boolean);
    return filters.length ? filters.join(' | ') : this.t('housekeeping.allCleaningTasks', 'All cleaning tasks');
  }

  get myTasksOnly() {
    return this.auth.hasAnyPermission(['housekeeping.task.start', 'housekeeping.task.complete', 'housekeeping.task.update']) &&
      !this.auth.hasAnyPermission([
        'housekeeping.task.assign',
        'housekeeping.task.inspect',
        'housekeeping.task.fail-inspection',
        'admin.manage',
      ]);
  }

  get canAssignTasks() {
    return this.auth.hasAnyPermission(['housekeeping.task.assign', 'admin.manage']);
  }

  get canInspectTasks() {
    return this.auth.hasAnyPermission(['housekeeping.task.inspect', 'admin.manage']);
  }

  get canFailInspectionTasks() {
    return this.auth.hasAnyPermission(['housekeeping.task.fail-inspection', 'admin.manage']);
  }

  get canCancelTasks() {
    return this.canAssignTasks;
  }

  get assignStaffOptions() {
    const users = [...this.staffWorkloads];
    const currentId = this.assignDialogTask?.assignedTo;
    if (currentId && !users.some(user => user.staffUserId === currentId)) {
      users.unshift({
        staffUserId: currentId,
        staffName: this.assignDialogTask?.assignedStaffName || currentId,
        email: null,
        userType: 'Staff',
        department: null,
        activeTasks: 0,
        roomCount: 0,
        pendingTasks: 0,
        assignedTasks: 0,
        inProgressTasks: 0,
        inspectionPendingTasks: 0,
        failedInspectionTasks: 0,
        urgentTasks: 0,
        lastAssignedOnUtc: null,
      });
    }

    return users;
  }

  get selectedAssignStaff() {
    return this.assignStaffOptions.find(user => user.staffUserId === this.assignSelectedUserId) ?? null;
  }

  get selectedAssignWorkload() {
    return this.workloadFor(this.assignSelectedUserId);
  }

  get assignWorkloadDate() {
    return this.assignDialogTask?.scheduledDate || (!this.overdueOnly ? this.taskDate : '');
  }

  get assignWorkloadDateLabel() {
    return this.assignWorkloadDate || this.t('housekeeping.today', 'Today');
  }

  get selectedWorkloadHint() {
    const workload = this.selectedAssignWorkload;
    if (workload.activeTasks >= 8) {
      return this.t('housekeeping.bucket.heavyLoad', 'Heavy bucket. Consider another staff member unless this is urgent.');
    }
    if (workload.activeTasks >= 4) {
      return this.t('housekeeping.bucket.moderateLoad', 'Moderate bucket. Good for normal work if timing allows.');
    }
    return this.t('housekeeping.bucket.lightLoad', 'Light bucket. Good candidate for this assignment.');
  }

  ngOnInit() {
    const params = this.route.snapshot.queryParamMap;
    this.hotelId = params.get('hotelId') ?? '';
    this.roomId = params.get('roomId') ?? '';
    this.taskDate = params.get('taskDate') ?? this.taskDate;
    this.taskType = params.get('taskType') ?? '';
    this.taskStatus = params.get('taskStatus') ?? '';
    this.priority = params.get('priority') ?? '';
    this.search = params.get('search') ?? '';
    this.overdueOnly = params.get('overdueOnly') === 'true' || params.get('overdue') === 'true';
    if (this.overdueOnly) this.taskDate = '';
    this.loadHotels();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.roomId = '';
    this.rooms = [];
    this.resetPagination();
    if (hotelId) {
      this.loadRooms();
      this.load();
    }
  }

  applyFilters() {
    this.resetPagination();
    this.load();
  }

  private loadHotels() {
    const accessibleHotels = this.accessibleHotelsFromSession();
    if (accessibleHotels.length) {
      this.hotels = accessibleHotels;
      if (!this.hotelId || !this.hotels.some(hotel => hotel.hotelId === this.hotelId)) {
        this.hotelId = this.hotels.find(hotel => hotel.isDefaultHotel)?.hotelId ?? this.hotels[0].hotelId;
      }
      if (this.hotelId) {
        this.loadRooms(true);
      }
      return;
    }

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
        this.errorMessage = this.t('housekeeping.error.loadHotels', 'Unable to load hotels.');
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
        this.rooms = [];
        if (loadTasks) {
          this.load();
          return;
        }
        this.errorMessage = this.t('housekeeping.error.loadRooms', 'Unable to load rooms.');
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
      taskDate: this.overdueOnly ? '' : this.taskDate,
      taskType: this.taskType,
      taskStatus: this.taskStatus,
      priority: this.priority,
      assignedTo: this.myTasksOnly ? this.auth.currentUser()?.userId : undefined,
      overdueOnly: this.overdueOnly,
      search: this.selectedRoomNumber() || this.search,
    }).subscribe({
      next: response => {
        this.rows = response.items ?? [];
        this.loading = false;
      },
      error: () => {
        this.errorMessage = this.t('housekeeping.error.loadTasks', 'Unable to load cleaning tasks.');
        this.loading = false;
      },
    });
  }

  assign(task: HousekeepingTask) {
    this.assignDialogTask = task;
    this.assignSelectedUserId = task.assignedTo || '';
    this.assignRemarks = '';
    this.staffError = '';
    this.staffWorkloadError = '';
    this.loadStaffWorkload();
  }

  closeAssignDialog() {
    if (this.assignSaving) return;
    this.assignDialogTask = null;
    this.assignSelectedUserId = '';
    this.assignRemarks = '';
    this.staffError = '';
    this.staffWorkloadError = '';
  }

  submitAssign() {
    if (!this.assignDialogTask) return;
    if (!this.assignSelectedUserId) {
      this.staffError = this.t('housekeeping.error.selectStaff', 'Select a staff user before assigning the task.');
      return;
    }

    this.assignSaving = true;
    this.staffError = '';
    this.service.assignTask(this.assignDialogTask.id, {
      assignedTo: this.assignSelectedUserId,
      taskRowVersion: this.assignDialogTask.rowVersion,
      remarks: this.assignRemarks,
    }).subscribe({
      next: () => {
        this.assignSaving = false;
        this.closeAssignDialog();
        this.load();
      },
      error: error => {
        this.assignSaving = false;
        this.staffError = error?.error?.message || error?.error?.error || this.t('housekeeping.error.assignTask', 'Unable to assign the cleaning task.');
      },
    });
  }

  start(task: HousekeepingTask) { this.service.startTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }
  complete(task: HousekeepingTask) { this.service.completeTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }
  inspect(task: HousekeepingTask) { this.service.inspectTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }
  cancel(task: HousekeepingTask) { this.service.cancelTask(task.id, { taskRowVersion: task.rowVersion }).subscribe(() => this.load()); }

  setOverdueOnly(value: boolean) {
    this.overdueOnly = !!value;
    if (this.overdueOnly) {
      this.taskDate = '';
    } else if (!this.taskDate) {
      this.taskDate = new Date().toISOString().slice(0, 10);
    }
  }

  fail(task: HousekeepingTask) {
    const failureReason = window.prompt(this.t('housekeeping.prompt.failureReason', 'Failure reason'), task.failureReason || '');
    if (!failureReason) return;
    this.service.failInspection(task.id, { taskRowVersion: task.rowVersion, failureReason, createReCleaningTask: true }).subscribe(() => this.load());
  }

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
    return this.t(`housekeeping.taskStatus.${status}`, this.splitEnumLabel(status));
  }

  taskTypeLabel(type: string) {
    return this.t(`housekeeping.taskType.${type}`, this.splitEnumLabel(type));
  }

  priorityLabel(priority: string) {
    return this.t(`housekeeping.priority.${priority}`, priority);
  }

  private countStatus(status: string) {
    return this.rows.filter(task => task.taskStatus === status).length;
  }

  private splitEnumLabel(value: string) {
    return value.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  staffUserLabel(user: HousekeepingStaffWorkload) {
    const name = user.staffName || user.email || user.staffUserId;
    const email = user.email && user.email !== name ? ` (${user.email})` : '';
    return `${name}${email} - ${user.userType}`;
  }

  staffUserOptionLabel(user: HousekeepingStaffWorkload) {
    const workload = this.workloadFor(user.staffUserId);
    return `${this.staffUserLabel(user)} - ${workload.activeTasks} active / ${workload.roomCount} rooms`;
  }

  staffDisplayName(user: HousekeepingStaffWorkload) {
    return user.staffName || user.email || user.staffUserId;
  }

  staffMeta(user: HousekeepingStaffWorkload) {
    return user.department ? `${user.userType} | ${user.department}` : user.userType;
  }

  selectAssignStaff(userId: string) {
    this.assignSelectedUserId = userId;
  }

  workloadFor(userId: string): HousekeepingStaffWorkload {
    return this.staffWorkloadByUserId.get(userId) ?? {
      staffUserId: userId,
      staffName: '',
      email: null,
      userType: 'Staff',
      department: null,
      activeTasks: 0,
      roomCount: 0,
      pendingTasks: 0,
      assignedTasks: 0,
      inProgressTasks: 0,
      inspectionPendingTasks: 0,
      failedInspectionTasks: 0,
      urgentTasks: 0,
      lastAssignedOnUtc: null,
    };
  }

  workloadTone(userId: string) {
    const activeTasks = this.workloadFor(userId).activeTasks;
    if (activeTasks >= 8) return 'busy';
    if (activeTasks >= 4) return 'steady';
    return 'light';
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private loadStaffWorkload() {
    if (!this.hotelId) return;
    this.staffWorkloadLoading = true;
    this.staffWorkloadError = '';
    this.staffError = '';
    this.service.staffWorkload(this.hotelId, { date: this.assignWorkloadDate }).subscribe({
      next: response => {
        this.staffWorkloads = response.items ?? [];
        this.staffWorkloadByUserId = new Map(this.staffWorkloads.map(item => [item.staffUserId, item]));
        this.staffWorkloadLoading = false;
        if (!this.staffWorkloads.length && !this.assignDialogTask?.assignedTo) {
          this.staffError = this.t('housekeeping.error.noStaffUsers', 'No active staff users were found. Create or activate a Staff user before assigning cleaning tasks.');
        }
      },
      error: () => {
        this.staffWorkloadLoading = false;
        this.staffWorkloadError = this.t('housekeeping.error.loadStaffWorkload', 'Unable to load staff workload.');
      },
    });
  }

  private resetPagination() {
    this.page = 1;
  }

  private accessibleHotelsFromSession(): HotelPropertyListItem[] {
    return (this.auth.currentUser()?.hotels ?? [])
      .filter(hotel => hotel.canAccessHotel)
      .map(hotel => ({
        hotelId: hotel.hotelId,
        hotelCode: '',
        hotelName: hotel.hotelName,
        defaultCurrencyCode: 'INR',
        status: 'Active',
        isDefaultHotel: hotel.isPrimaryHotel,
        createdOnUtc: '',
      }));
  }
}
