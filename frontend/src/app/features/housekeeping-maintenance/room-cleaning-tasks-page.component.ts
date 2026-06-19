import { CommonModule } from '@angular/common';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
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
import {
  ShellTopFilterDrawerService,
  type ShellTopFilterConfig,
  type ShellTopFilterOption,
  type ShellTopFilterValues,
} from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { TranslatePipe } from '../../shared/pipes/translate.pipe';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

type ReCleaningAssignmentMode = 'same' | 'other' | 'unassigned';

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
          <span>{{ 'common.search' | t }}</span>
          <input [(ngModel)]="search" [placeholder]="'housekeeping.searchRoomOrTask' | t" />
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
          @if (canViewHousekeepingSupervisorScreens) {
            <section class="hm-board-links">
              <a [routerLink]="['/admin/housekeeping-maintenance/dashboard']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.dashboard.shortTitle' | t }}</a>
              <a [routerLink]="['/admin/housekeeping-maintenance/room-status-board']" [queryParams]="{ hotelId: hotelId }">{{ 'housekeeping.board.shortTitle' | t }}</a>
            </section>
          }
        </header>

        <section class="hm-table-wrap">
          <table>
            <thead>
              <tr>
                <th>{{ 'housekeeping.taskNumber' | t }}</th>
                <th>{{ 'housekeeping.room' | t }}</th>
                <th>{{ 'housekeeping.type' | t }}</th>
                <th>{{ t('housekeeping.followUp', 'Follow-up') }}</th>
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
                  <td>
                    <section class="hm-task-type-cell">
                      <strong>{{ taskTypeLabel(task.taskType) }}</strong>
                      @if (isReCleaningTask(task)) {
                        <span class="hm-task-type-badge">{{ t('housekeeping.followUpTask', 'Follow-up task') }}</span>
                      }
                    </section>
                  </td>
                  <td>
                    @if (taskTraceTitle(task)) {
                      <section class="hm-task-trace" [ngClass]="taskTraceClass(task)">
                        <strong>{{ taskTraceTitle(task) }}</strong>
                        <span>{{ taskTraceDetail(task) }}</span>
                        @if (task.failureReason) {
                          <small>{{ truncateText(task.failureReason, 92) }}</small>
                        }
                      </section>
                    } @else {
                      <span class="hm-muted">--</span>
                    }
                  </td>
                  <td><span class="hm-priority" [ngClass]="priorityClass(task.priority)">{{ priorityLabel(task.priority) }}</span></td>
                  <td>
                    <section class="hm-assignee-cell">
                      <strong>{{ task.assignedStaffName || t('housekeeping.unassigned', 'Unassigned') }}</strong>
                      @if (isReCleaningTask(task)) {
                        <span>{{ task.assignedStaffName ? t('housekeeping.followUpAssignee', 'Follow-up assignee') : t('housekeeping.awaitingAssignment', 'Awaiting assignment') }}</span>
                      }
                    </section>
                  </td>
                  <td><span class="hm-pill" [ngClass]="statusClass(task.taskStatus)">{{ statusLabel(task.taskStatus) }}</span></td>
                  <td>{{ task.scheduledDate || '--' }}</td>
                  <td>{{ task.startedOnUtc | date: 'short' }}</td>
                  <td>{{ task.completedOnUtc | date: 'short' }}</td>
                  <td class="hm-actions">
                    @if (canAssignTasks) {
                      <button
                        class="hm-action"
                        [ngClass]="assignmentActionClass(task)"
                        type="button"
                        (click)="assign(task)"
                        [disabled]="!canChangeAssignment(task)"
                      >
                        {{ assignmentActionLabel(task) }}
                      </button>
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
                      <button class="hm-action hm-action-cancel" type="button" (click)="cancel(task)" [disabled]="!canCancelTask(task)">{{ 'common.cancel' | t }}</button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr><td colspan="11" class="hm-empty">{{ loading ? ('housekeeping.loadingTasks' | t) : ('housekeeping.noCleaningTasksFound' | t) }}</td></tr>
              }
            </tbody>
          </table>
        </section>

        <section class="hm-task-cards">
          @for (task of pagedRows; track task.id) {
            <article class="hm-task-card">
              <header>
                <section class="hm-task-card-title">
                  <strong>{{ task.roomNumber }}</strong>
                  <span>{{ task.roomTypeName }}</span>
                </section>
                <span class="hm-pill" [ngClass]="statusClass(task.taskStatus)">{{ statusLabel(task.taskStatus) }}</span>
              </header>
              <section class="hm-card-status">
                <span class="hm-card-type">{{ taskTypeLabel(task.taskType) }}</span>
                <span class="hm-priority" [ngClass]="priorityClass(task.priority)">{{ priorityLabel(task.priority) }}</span>
                <span class="hm-card-assignee">{{ task.assignedStaffName || ('housekeeping.unassigned' | t) }}</span>
              </section>
              @if (taskTraceTitle(task)) {
                <section class="hm-task-trace" [ngClass]="taskTraceClass(task)">
                  <strong>{{ taskTraceTitle(task) }}</strong>
                  <span>{{ taskTraceDetail(task) }}</span>
                  @if (task.failureReason) {
                    <small>{{ truncateText(task.failureReason, 120) }}</small>
                  }
                </section>
              }
              <section class="hm-card-detail">
                <section>
                  <span>{{ 'housekeeping.taskNumber' | t }}</span>
                  <strong class="hm-card-task-number">{{ task.taskNumber }}</strong>
                </section>
                <section>
                  <span>{{ 'housekeeping.scheduled' | t }}</span>
                  <strong>{{ task.scheduledDate || '--' }}</strong>
                </section>
                <section>
                  <span>{{ 'housekeeping.started' | t }}</span>
                  <strong>{{ task.startedOnUtc ? (task.startedOnUtc | date: 'short') : '--' }}</strong>
                </section>
                <section>
                  <span>{{ 'housekeeping.completed' | t }}</span>
                  <strong>{{ task.completedOnUtc ? (task.completedOnUtc | date: 'short') : '--' }}</strong>
                </section>
              </section>
              @if (hasCardActions(task)) {
                <footer class="hm-actions hm-card-actions">
                  @if (canAssignTasks) {
                    <button
                      class="hm-action"
                      [ngClass]="assignmentActionClass(task)"
                      type="button"
                      (click)="assign(task)"
                      [disabled]="!canChangeAssignment(task)"
                    >
                      {{ assignmentActionLabel(task) }}
                    </button>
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
                    <button class="hm-action hm-action-cancel" type="button" (click)="cancel(task)" [disabled]="!canCancelTask(task)">{{ 'common.cancel' | t }}</button>
                  }
                </footer>
              }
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

      @if (failDialogTask) {
        <section class="hm-dialog-backdrop" (click)="closeFailDialog()">
          <article
            class="hm-dialog hm-fail-dialog"
            role="dialog"
            aria-modal="true"
            [attr.aria-label]="t('housekeeping.failInspection', 'Fail Inspection')"
            (click)="$event.stopPropagation()"
          >
            <header>
              <section>
                <span>{{ t('housekeeping.tasks.inspectionDialogEyebrow', 'Supervisor Review') }}</span>
                <h2>{{ t('housekeeping.failInspection', 'Fail Inspection') }}</h2>
                <p>{{ failDialogTask.taskNumber }} | {{ failDialogTask.roomNumber }} - {{ failDialogTask.roomTypeName }}</p>
              </section>
              <button class="hm-dialog-close" type="button" (click)="closeFailDialog()" [disabled]="failSaving" aria-label="Close">x</button>
            </header>

            <section class="hm-fail-context">
              <span><b>{{ t('housekeeping.room', 'Room') }}</b>{{ failDialogTask.roomNumber }}</span>
              <span><b>{{ t('common.status', 'Status') }}</b>{{ statusLabel(failDialogTask.taskStatus) }}</span>
              <span><b>{{ t('housekeeping.assignedTo', 'Assigned To') }}</b>{{ failDialogTask.assignedStaffName || t('housekeeping.unassigned', 'Unassigned') }}</span>
            </section>

            @if (failError) {
              <section class="hm-alert hm-dialog-alert">{{ failError }}</section>
            }

            <section class="hm-fail-review-grid">
              <label class="hm-field hm-fail-reason">
                <span>{{ t('housekeeping.failureReason', 'Failure Reason') }} <b>*</b></span>
                <textarea
                  [(ngModel)]="failReason"
                  [disabled]="failSaving"
                  rows="4"
                  maxlength="500"
                  autofocus
                  [placeholder]="t('housekeeping.failureReasonPlaceholder', 'Example: Bathroom floor not cleaned, linen missing, amenities not replenished...')"
                ></textarea>
                <small>{{ failReason.trim().length }} / 500</small>
              </label>

              <section class="hm-fail-impact">
                <strong>{{ t('housekeeping.failImpactTitle', 'After failing this inspection') }}</strong>
                <span>{{ t('housekeeping.failImpactDirty', 'Room housekeeping status will return to Dirty.') }}</span>
                <span>{{ t('housekeeping.failImpactAssignable', 'The room will stay unavailable until it is cleaned and inspected again.') }}</span>
              </section>
            </section>

            <label class="hm-dialog-check">
              <input type="checkbox" [(ngModel)]="failCreateReCleaningTask" [disabled]="failSaving" />
              <span>
                <strong>{{ t('housekeeping.createReCleaningTask', 'Create re-cleaning task') }}</strong>
                <small>{{ t('housekeeping.createReCleaningTaskHint', 'Recommended when the room needs another cleaning cycle before assignment.') }}</small>
              </span>
            </label>

            @if (failCreateReCleaningTask) {
              <section class="hm-recleaning-panel">
                <header>
                  <section>
                    <strong>{{ t('housekeeping.assignReCleaningTo', 'Assign re-cleaning to') }}</strong>
                    <span>{{ t('housekeeping.assignReCleaningHint', 'Choose who should receive the follow-up cleaning task.') }}</span>
                  </section>
                  @if (staffWorkloadLoading) {
                    <span>{{ t('common.loading', 'Loading...') }}</span>
                  }
                </header>

                <section class="hm-recleaning-options" role="group" [attr.aria-label]="t('housekeeping.assignReCleaningTo', 'Assign re-cleaning to')">
                  <button
                    type="button"
                    class="hm-recleaning-option"
                    [class.active]="failAssignmentMode === 'same'"
                    (click)="setFailAssignmentMode('same')"
                    [disabled]="failSaving || !failDialogTask.assignedTo"
                  >
                    <span class="hm-option-check"></span>
                    <strong>{{ t('housekeeping.sameStaff', 'Same staff') }}</strong>
                    <span>{{ failDialogTask.assignedStaffName || t('housekeeping.noAssignedStaff', 'No assigned staff') }}</span>
                  </button>
                  <button
                    type="button"
                    class="hm-recleaning-option"
                    [class.active]="failAssignmentMode === 'other'"
                    (click)="setFailAssignmentMode('other')"
                    [disabled]="failSaving || staffWorkloadLoading || failOtherStaffOptions.length === 0"
                  >
                    <span class="hm-option-check"></span>
                    <strong>{{ t('housekeeping.chooseAnotherStaff', 'Choose another staff') }}</strong>
                    <span>{{ failOtherStaffOptions.length ? t('housekeeping.compareWorkload', 'Compare workload') : t('housekeeping.noOtherStaff', 'No other staff available') }}</span>
                  </button>
                  <button
                    type="button"
                    class="hm-recleaning-option"
                    [class.active]="failAssignmentMode === 'unassigned'"
                    (click)="setFailAssignmentMode('unassigned')"
                    [disabled]="failSaving"
                  >
                    <span class="hm-option-check"></span>
                    <strong>{{ t('housekeeping.leaveUnassigned', 'Leave unassigned') }}</strong>
                    <span>{{ t('housekeeping.supervisorAssignLater', 'Supervisor assigns later') }}</span>
                  </button>
                </section>

                @if (failAssignmentMode === 'same' && failDialogTask.assignedTo) {
                  <section class="hm-assignment-result">
                    <section>
                      <strong>{{ failDialogTask.assignedStaffName || failDialogTask.assignedTo }}</strong>
                      <span>{{ t('housekeeping.sameStaffHint', 'The new re-cleaning task will go back to this staff member.') }}</span>
                    </section>
                    <span class="hm-load-badge" [ngClass]="workloadTone(failDialogTask.assignedTo)">
                      {{ workloadFor(failDialogTask.assignedTo).activeTasks }} {{ t('housekeeping.activeShort', 'active') }}
                    </span>
                  </section>
                }

                @if (failAssignmentMode === 'other') {
                  @if (failOtherStaffOptions.length) {
                    <section class="hm-recleaning-staff-grid">
                      <label class="hm-field">
                        <span>{{ t('housekeeping.staffUser', 'Staff User') }} <b>*</b></span>
                        <select [(ngModel)]="failSelectedUserId" [disabled]="staffWorkloadLoading || failSaving">
                          <option value="">{{ staffWorkloadLoading ? t('common.loading', 'Loading...') : t('housekeeping.selectStaff', 'Select staff') }}</option>
                          @for (user of failOtherStaffOptions; track user.staffUserId) {
                            <option [value]="user.staffUserId">{{ staffUserOptionLabel(user) }}</option>
                          }
                        </select>
                      </label>

                      @if (selectedFailStaff) {
                        <p class="hm-workload-note hm-fail-selected-note" [ngClass]="workloadTone(failSelectedUserId)">{{ selectedFailWorkloadHint }}</p>
                      }
                    </section>
                    <section class="hm-workload-list hm-fail-workload-list">
                      @for (user of failOtherStaffOptions; track user.staffUserId) {
                        <button
                          type="button"
                          class="hm-workload-row"
                          [class.active]="failSelectedUserId === user.staffUserId"
                          (click)="selectFailStaff(user.staffUserId)"
                          [disabled]="failSaving"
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
                  } @else {
                    <section class="hm-dialog-inline-alert">
                      {{ t('housekeeping.noOtherStaffHint', 'No other housekeeping staff is available for this hotel. Use Same staff or Leave unassigned.') }}
                    </section>
                  }
                }

                @if (failAssignmentMode === 'unassigned') {
                  <section class="hm-assignment-result muted">
                    <section>
                      <strong>{{ t('housekeeping.pendingSupervisorQueue', 'Pending supervisor queue') }}</strong>
                      <span>{{ t('housekeeping.pendingSupervisorQueueHint', 'The re-cleaning task will be created without an assignee.') }}</span>
                    </section>
                  </section>
                }
              </section>
            }

            <footer class="hm-dialog-actions">
              <button class="hm-action hm-action-cancel" type="button" (click)="closeFailDialog()" [disabled]="failSaving">
                {{ 'common.cancel' | t }}
              </button>
              <button class="hm-action hm-action-fail" type="button" (click)="submitFailInspection()" [disabled]="failSaving || failReason.trim().length < 3 || (failCreateReCleaningTask && failAssignmentMode === 'other' && !failSelectedUserId)">
                {{ failSaving ? t('common.saving', 'Saving...') : t('housekeeping.confirmFailInspection', 'Fail Inspection') }}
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
    .hm-toolbar { display: grid; grid-template-columns: minmax(280px, 1fr) auto; gap: 10px; align-items: end; min-width: 0; padding: 12px; border: 1px solid #c8d3df; background: #fff; }
    .hm-toolbar label { max-width: 560px; }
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
    table { width: 100%; min-width: max(1480px, 100%); border-collapse: collapse; }
    th, td { padding: 11px 10px; border-bottom: 1px solid #e2e8f0; text-align: left; vertical-align: middle; }
    th { position: sticky; top: 0; z-index: 1; background: #eef3f8; color: #425670; font-size: 12px; font-weight: 900; }
    tbody tr:hover { background: #f8fbfd; }
    td strong { color: #183855; font-weight: 900; }
    td span { display: block; color: #64748b; font-size: 12px; }
    .hm-task-number { color: #082b4f; font-size: 13px; }
    .hm-task-type-cell, .hm-assignee-cell { display: grid; gap: 4px; min-width: 0; }
    .hm-task-type-cell strong, .hm-assignee-cell strong { color: #183855; font-size: 13px; font-weight: 900; }
    .hm-task-type-badge { display: inline-flex; width: fit-content; align-items: center; border: 1px solid #c4b5fd; border-radius: 999px; background: #f5f3ff; color: #5b21b6; padding: 3px 8px; font-size: 11px; font-weight: 900; }
    .hm-assignee-cell span { color: #6f7f94; font-size: 11px; font-weight: 800; }
    .hm-muted { color: #91a0b2 !important; font-weight: 800; }
    .hm-task-trace { display: grid; gap: 3px; max-width: 260px; border-left: 3px solid #cbd5e1; background: #f8fafc; padding: 7px 9px; }
    .hm-task-trace strong { color: #334155; font-size: 12px; font-weight: 900; }
    .hm-task-trace span { color: #5f7087; font-size: 11px; font-weight: 800; line-height: 1.35; }
    .hm-task-trace small { color: #7c2d12; font-size: 11px; font-weight: 800; line-height: 1.35; }
    .hm-task-trace.recleaning { border-left-color: #7c3aed; background: #f7f3ff; }
    .hm-task-trace.recleaning strong { color: #4c1d95; }
    .hm-task-trace.failed { border-left-color: #dc2626; background: #fff5f5; }
    .hm-task-trace.failed strong { color: #991b1b; }
    .hm-action-reassign { --hm-action-bg: #fff7e8; --hm-action-border: #efc47f; --hm-action-color: #814102; --hm-action-hover-bg: #ffefd2; --hm-action-hover-border: #dfa85c; }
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
    .hm-task-card-title { display: grid; gap: 3px; min-width: 0; }
    .hm-task-card-title strong { color: #082b4f; line-height: 1.1; }
    .hm-task-card-title span { color: #66788d; font-size: 12px; font-weight: 800; }
    .hm-card-type, .hm-card-assignee { display: inline-flex !important; width: fit-content; align-items: center; min-height: 24px; border: 1px solid #d8e2ec; border-radius: 999px; background: #f8fafc; color: #344961 !important; padding: 3px 9px; font-size: 12px !important; font-weight: 900 !important; }
    .hm-card-assignee { border-color: #c9dff3; background: #f2f8ff; color: #0b4b79 !important; }
    .hm-card-detail section { display: grid; gap: 4px; min-width: 0; border: 1px solid #dbe6f0; background: #f9fbfd; padding: 9px; }
    .hm-card-detail span { color: #64748b; font-size: 11px; font-weight: 900; text-transform: uppercase; }
    .hm-card-detail strong { min-width: 0; color: #173654; font-size: 12px; line-height: 1.35; overflow-wrap: anywhere; }
    .hm-card-task-number { font-family: inherit; }
    .hm-card-actions { align-items: stretch; }
    .hm-fail-dialog { width: min(900px, calc(100vw - 28px)) !important; gap: 11px !important; padding: 16px 18px !important; }
    .hm-fail-dialog .hm-dialog-actions { position: sticky; bottom: -16px; z-index: 2; margin: 0 -18px -16px; padding: 12px 18px 14px !important; border-top: 1px solid #dce6f0; background: rgba(255, 255, 255, .96); box-shadow: 0 -10px 18px rgba(15, 38, 64, .06); }
    .hm-fail-context { display: flex; flex-wrap: wrap; gap: 7px; padding-bottom: 1px; }
    .hm-fail-context span { display: inline-flex; align-items: center; gap: 7px; min-height: 30px; border: 1px solid #d9e4ef; border-radius: 999px; background: #f8fbfd; color: #0b2b4c; padding: 5px 10px; font-size: 12px; font-weight: 900; }
    .hm-fail-context b { color: #64748b; font-size: 10px; font-weight: 900; text-transform: uppercase; }
    .hm-fail-review-grid { display: grid; grid-template-columns: minmax(0, 1.55fr) minmax(260px, .8fr); gap: 12px; align-items: stretch; }
    .hm-fail-reason { min-height: 100%; }
    .hm-fail-reason textarea { min-height: 112px !important; }
    .hm-fail-reason small { justify-self: end; color: #7b8da2; font-size: 11px; font-weight: 800; }
    .hm-fail-impact { display: grid; align-content: center; gap: 8px; border: 1px solid #f0c7c7; border-left: 4px solid #b91c1c; background: #fff7f7; padding: 12px; color: #7f1d1d; }
    .hm-fail-impact strong { color: #7f1d1d; font-size: 13px; }
    .hm-fail-impact span { position: relative; color: #8a3030; padding-left: 14px; font-size: 12px; font-weight: 800; line-height: 1.45; }
    .hm-fail-impact span::before { content: ""; position: absolute; left: 1px; top: .58em; width: 5px; height: 5px; border-radius: 50%; background: #b91c1c; }
    .hm-dialog-check { display: flex; gap: 10px; align-items: flex-start; border: 1px solid #d9e4ef; border-radius: 8px; background: #f8fbfd; padding: 10px 12px; }
    .hm-dialog-check input { width: 18px; min-width: 18px; height: 18px; margin-top: 2px; accent-color: #0c4a6e; }
    .hm-dialog-check span { display: grid; gap: 3px; min-width: 0; }
    .hm-dialog-check strong { color: #0b2b4c; font-size: 13px; font-weight: 900; }
    .hm-dialog-check small { color: #64748b; font-size: 12px; font-weight: 800; line-height: 1.35; }
    .hm-recleaning-panel { display: grid; gap: 10px; border: 1px solid #d5e0eb; border-radius: 8px; background: #f9fcff; padding: 11px; }
    .hm-recleaning-panel > header { display: flex; align-items: flex-start; justify-content: space-between; gap: 10px; padding: 0; border: 0; background: transparent; }
    .hm-recleaning-panel > header strong { display: block; color: #0b2b4c; font-size: 13px; }
    .hm-recleaning-panel > header span { color: #65788e; font-size: 12px; font-weight: 800; }
    .hm-recleaning-options { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 8px; }
    .hm-recleaning-option { position: relative; display: grid; grid-template-columns: 18px minmax(0, 1fr); gap: 4px 8px; align-content: start; min-height: 66px; border: 1px solid #d2dee9; border-radius: 8px; background: #fff; color: #0b2b4c; padding: 9px 10px; text-align: left; white-space: normal; }
    .hm-recleaning-option:not(:disabled):hover { border-color: #9ac4e6; background: #f7fbff; }
    .hm-recleaning-option.active { border-color: #87b7e2; background: #eef7ff; box-shadow: inset 0 0 0 1px #87b7e2; }
    .hm-recleaning-option .hm-option-check { grid-row: span 2; width: 16px; height: 16px; margin-top: 1px; border: 2px solid #bed0df; border-radius: 50%; background: #fff; }
    .hm-recleaning-option.active .hm-option-check { border-color: #0c5d8d; box-shadow: inset 0 0 0 4px #fff; background: #0c5d8d; }
    .hm-recleaning-option strong { color: #0b2b4c; font-size: 12px; font-weight: 900; }
    .hm-recleaning-option span:not(.hm-option-check) { color: #64748b; font-size: 11px; font-weight: 800; line-height: 1.35; }
    .hm-recleaning-staff-grid { display: grid; grid-template-columns: minmax(0, 1.2fr) minmax(230px, .8fr); gap: 10px; align-items: end; }
    .hm-assignment-result { display: flex; align-items: center; justify-content: space-between; gap: 10px; min-width: 0; border: 1px solid #d4e5f6; border-radius: 8px; background: #f5faff; padding: 10px 12px; }
    .hm-assignment-result section { display: grid; gap: 3px; min-width: 0; }
    .hm-assignment-result strong { color: #0b2b4c; font-size: 13px; font-weight: 900; }
    .hm-assignment-result span:not(.hm-load-badge) { color: #61728a; font-size: 12px; font-weight: 800; line-height: 1.35; }
    .hm-assignment-result.muted { background: #f8fafc; }
    .hm-fail-selected-note { align-self: end; min-height: 40px; display: flex !important; align-items: center; }
    .hm-fail-workload-list { max-height: 104px !important; border-radius: 8px; }
    @media (max-width: 1500px) {
      .hm-heading { grid-template-columns: 1fr; }
    }
    @media (max-width: 1360px) {
      .hm-summary { grid-template-columns: repeat(3, minmax(150px, 1fr)); }
    }
    @media (max-width: 1180px) {
      .hm-toolbar { grid-template-columns: minmax(280px, 1fr) auto; }
      .hm-table-wrap { max-height: none; }
    }
    @media (max-width: 900px) {
      .hm-page { overflow-x: hidden; padding-bottom: 82px; }
      .hm-heading { padding: 14px; }
      .hm-heading h1 { font-size: 22px; }
      .hm-heading-metrics { grid-template-columns: repeat(3, minmax(0, 1fr)); }
      .hm-heading-metrics article, .hm-summary article { min-height: 68px; padding: 10px; }
      .hm-heading-metrics strong, .hm-summary strong { font-size: 23px; }
      .hm-toolbar { grid-template-columns: minmax(240px, 1fr) auto; }
      input, select, .hm-primary { height: 44px; }
      .hm-checkbox { min-height: 44px; }
      .hm-summary { grid-template-columns: repeat(3, minmax(0, 1fr)); }
      .hm-table-wrap { display: none; }
      .hm-task-cards { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 12px; padding: 12px; padding-bottom: 20px; }
      .hm-task-card { display: grid; gap: 12px; min-width: 0; padding: 13px; border: 1px solid #cfdbe7; border-radius: 8px; background: #fff; box-shadow: 0 2px 7px rgba(15, 38, 64, .06); }
      .hm-task-card header { display: grid; grid-template-columns: minmax(0, 1fr) auto; gap: 10px; align-items: start; padding: 0; border: 0; background: transparent; }
      .hm-task-card-title strong { font-size: 24px; }
      .hm-card-status { display: flex; flex-wrap: wrap; gap: 7px; align-items: center; }
      .hm-card-status > span:not(.hm-priority) { color: #64748b; font-size: 12px; font-weight: 900; }
      .hm-task-card .hm-task-trace { max-width: none; }
      .hm-card-detail { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 8px; }
      .hm-card-detail section:first-child { grid-column: 1 / -1; }
      .hm-card-actions { grid-template-columns: repeat(auto-fit, minmax(128px, 1fr)); gap: 8px; }
      .hm-card-actions button { min-height: 44px !important; padding: 9px 12px !important; }
      :host .hm-task-card .hm-card-actions button:disabled { display: none !important; }
    }
    @media (max-width: 991px) {
      :host { display: block; height: auto; }
      .hm-page { height: auto; min-height: calc(100vh - 60px); overflow-y: visible; }
    }
    @media (max-width: 640px) {
      .hm-page { gap: 10px; padding: 9px; padding-bottom: 76px; }
      .hm-heading, .hm-toolbar { padding: 12px; }
      .hm-heading h1 { font-size: 20px; }
      .hm-heading > section:first-child > span { font-size: 12px; line-height: 1.4; }
      .hm-heading-metrics { grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 7px; }
      .hm-heading-metrics article { min-height: 58px; padding: 8px; }
      .hm-heading-metrics span { font-size: 10px; line-height: 1.2; }
      .hm-heading-metrics strong { font-size: 21px; }
      .hm-toolbar { grid-template-columns: 1fr; gap: 9px; }
      .hm-toolbar label { max-width: none; }
      .hm-summary { grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 8px; }
      .hm-summary article { min-height: 62px; padding: 9px; }
      .hm-summary span { font-size: 11px; line-height: 1.25; }
      .hm-board > header { align-items: stretch; flex-direction: column; }
      .hm-board-links { flex-direction: column; }
      .hm-task-cards { grid-template-columns: 1fr; gap: 10px; padding: 10px; }
      .hm-task-card { padding: 12px; }
      .hm-task-card-title strong { font-size: 26px; }
      .hm-card-actions { grid-template-columns: 1fr; }
      .hm-fail-review-grid, .hm-recleaning-staff-grid { grid-template-columns: 1fr; }
      .hm-recleaning-options { grid-template-columns: 1fr; }
    }
    @media (max-width: 420px) {
      .hm-page { padding: 8px; padding-bottom: 72px; }
      .hm-heading-metrics { grid-template-columns: 1fr 1fr 1fr; }
      .hm-heading-metrics article { padding: 7px; }
      .hm-summary { grid-template-columns: 1fr 1fr; }
      .hm-card-detail { grid-template-columns: 1fr; }
      .hm-card-detail section:first-child { grid-column: auto; }
      .hm-pill, .hm-priority { min-width: 0; }
    }
  `],
})
export class RoomCleaningTasksPageComponent implements OnInit, OnDestroy {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly roomApi = inject(RoomApiService);
  private readonly service = inject(HousekeepingMaintenanceService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly translations = inject(TranslationService);
  private readonly shellFilters = inject(ShellTopFilterDrawerService);
  private unregisterShellFilters: (() => void) | null = null;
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
  failDialogTask: HousekeepingTask | null = null;
  failReason = '';
  failCreateReCleaningTask = true;
  failAssignmentMode: ReCleaningAssignmentMode = 'same';
  failSelectedUserId = '';
  failSaving = false;
  failError = '';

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

  get canViewHousekeepingSupervisorScreens() {
    return this.auth.hasAnyPermission([
      'housekeeping.task.assign',
      'housekeeping.task.inspect',
      'housekeeping.task.fail-inspection',
      'admin.manage',
    ]);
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

  get failOtherStaffOptions() {
    const currentId = this.failDialogTask?.assignedTo;
    return [...this.staffWorkloads]
      .filter(user => user.staffUserId !== currentId)
      .sort((first, second) => {
        const firstWorkload = first.activeTasks - second.activeTasks;
        if (firstWorkload !== 0) return firstWorkload;
        return this.staffDisplayName(first).localeCompare(this.staffDisplayName(second));
      });
  }

  get selectedFailStaff() {
    return this.failOtherStaffOptions.find(user => user.staffUserId === this.failSelectedUserId) ?? null;
  }

  get selectedFailWorkload() {
    return this.workloadFor(this.failSelectedUserId);
  }

  get selectedFailWorkloadHint() {
    const workload = this.selectedFailWorkload;
    if (workload.activeTasks >= 8) {
      return this.t('housekeeping.bucket.heavyLoad', 'Heavy bucket. Consider another staff member unless this is urgent.');
    }
    if (workload.activeTasks >= 4) {
      return this.t('housekeeping.bucket.moderateLoad', 'Moderate bucket. Good for normal work if timing allows.');
    }
    return this.t('housekeeping.bucket.lightLoad', 'Light bucket. Good candidate for this assignment.');
  }

  get assignWorkloadDate() {
    return this.assignDialogTask?.scheduledDate || this.failDialogTask?.scheduledDate || (!this.overdueOnly ? this.taskDate : '');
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
    this.registerShellFilters();
    this.loadHotels();
  }

  ngOnDestroy() {
    this.unregisterShellFilters?.();
  }

  changeHotel(hotelId: string) {
    this.hotelId = hotelId;
    this.roomId = '';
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
    const accessibleHotels = this.accessibleHotelsFromSession();
    if (accessibleHotels.length) {
      this.hotels = accessibleHotels;
      if (!this.hotelId || !this.hotels.some(hotel => hotel.hotelId === this.hotelId)) {
        this.hotelId = this.hotels.find(hotel => hotel.isDefaultHotel)?.hotelId ?? this.hotels[0].hotelId;
      }
      if (this.hotelId) {
        this.registerShellFilters();
        this.loadRooms(true);
      } else {
        this.registerShellFilters();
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
          this.registerShellFilters();
          this.loadRooms(true);
        } else {
          this.registerShellFilters();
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
        this.registerShellFilters();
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

  load() {
    if (!this.hotelId) {
      this.rows = [];
      return;
    }
    this.loading = true;
    this.errorMessage = '';
    this.service.tasks(this.hotelId, {
      taskDate: this.overdueOnly ? '' : this.taskDate,
      taskType: this.taskType,
      taskStatus: this.taskStatus,
      priority: this.priority,
      assignedTo: this.myTasksOnly ? this.auth.currentUser()?.userId : undefined,
      overdueOnly: this.overdueOnly,
      roomId: this.roomId || undefined,
      search: this.search,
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
    this.registerShellFilters();
  }

  fail(task: HousekeepingTask) {
    this.failDialogTask = task;
    this.failReason = task.failureReason || '';
    this.failCreateReCleaningTask = true;
    this.failAssignmentMode = task.assignedTo ? 'same' : 'unassigned';
    this.failSelectedUserId = task.assignedTo || '';
    this.failError = '';
    this.staffWorkloadError = '';
    this.loadStaffWorkload();
  }

  closeFailDialog() {
    if (this.failSaving) return;
    this.failDialogTask = null;
    this.failReason = '';
    this.failCreateReCleaningTask = true;
    this.failAssignmentMode = 'same';
    this.failSelectedUserId = '';
    this.failError = '';
    this.staffWorkloadError = '';
  }

  submitFailInspection() {
    if (!this.failDialogTask) return;

    const failureReason = this.failReason.trim();
    if (failureReason.length < 3) {
      this.failError = this.t('housekeeping.error.failureReasonRequired', 'Enter a clear failure reason before failing the inspection.');
      return;
    }
    if (this.failCreateReCleaningTask && this.failAssignmentMode === 'other' && !this.failSelectedUserId) {
      this.failError = this.t('housekeeping.error.selectReCleaningStaff', 'Select a staff user for the re-cleaning task.');
      return;
    }

    this.failSaving = true;
    this.failError = '';
    const reCleaningAssignedTo = this.failCreateReCleaningTask
      ? this.reCleaningAssignedTo()
      : null;
    this.service.failInspection(this.failDialogTask.id, {
      taskRowVersion: this.failDialogTask.rowVersion,
      failureReason,
      createReCleaningTask: this.failCreateReCleaningTask,
      reCleaningAssignedTo,
    }).subscribe({
      next: () => {
        this.failSaving = false;
        this.closeFailDialog();
        this.load();
      },
      error: error => {
        this.failSaving = false;
        this.failError = error?.error?.message || error?.error?.error || this.t('housekeeping.error.failInspection', 'Unable to fail the inspection.');
      },
    });
  }

  private reCleaningAssignedTo() {
    if (!this.failDialogTask || this.failAssignmentMode === 'unassigned') return null;
    if (this.failAssignmentMode === 'same') return this.failDialogTask.assignedTo || null;
    return this.failSelectedUserId || null;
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

  assignmentActionLabel(task: HousekeepingTask) {
    return task.assignedTo
      ? this.t('housekeeping.reassign', 'Reassign')
      : this.t('housekeeping.assign', 'Assign');
  }

  assignmentActionClass(task: HousekeepingTask) {
    return task.assignedTo ? 'hm-action-reassign' : 'hm-action-assign';
  }

  canChangeAssignment(task: HousekeepingTask) {
    return !['Cancelled', 'Completed', 'Inspected'].includes(task.taskStatus);
  }

  canCancelTask(task: HousekeepingTask) {
    return !['Cancelled', 'Completed', 'Inspected'].includes(task.taskStatus);
  }

  hasCardActions(task: HousekeepingTask) {
    return (this.canAssignTasks && this.canChangeAssignment(task)) ||
      task.actions.canStartCleaning ||
      task.actions.canMarkClean ||
      (this.canInspectTasks && task.actions.canInspect) ||
      (this.canFailInspectionTasks && task.actions.canFailInspection) ||
      (this.canCancelTasks && this.canCancelTask(task));
  }

  isReCleaningTask(task: HousekeepingTask) {
    return task.taskType === 'ReCleaning';
  }

  taskTraceTitle(task: HousekeepingTask) {
    if (this.isReCleaningTask(task)) {
      return this.t('housekeeping.reCleaningTraceTitle', 'Re-cleaning follow-up');
    }
    if (task.taskStatus === 'FailedInspection') {
      return this.t('housekeeping.failedInspectionTraceTitle', 'Inspection failed');
    }
    return '';
  }

  taskTraceDetail(task: HousekeepingTask) {
    if (this.isReCleaningTask(task)) {
      return task.assignedStaffName
        ? this.t('housekeeping.reCleaningAssignedTrace', 'Created after failed inspection and assigned to {staff}.', { staff: task.assignedStaffName })
        : this.t('housekeeping.reCleaningUnassignedTrace', 'Created after failed inspection and waiting for assignment.');
    }
    if (task.taskStatus === 'FailedInspection') {
      return this.t('housekeeping.failedInspectionTrace', 'Room returned to Dirty. Re-cleaning is required before assignment.');
    }
    return '';
  }

  taskTraceClass(task: HousekeepingTask) {
    if (this.isReCleaningTask(task)) return 'recleaning';
    if (task.taskStatus === 'FailedInspection') return 'failed';
    return '';
  }

  truncateText(value: string | null | undefined, maxLength: number) {
    const text = (value || '').trim();
    if (text.length <= maxLength) return text;
    return `${text.slice(0, Math.max(0, maxLength - 3)).trim()}...`;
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

  setFailAssignmentMode(mode: ReCleaningAssignmentMode) {
    if (mode === 'same' && !this.failDialogTask?.assignedTo) return;
    if (mode === 'other' && !this.failOtherStaffOptions.length) return;
    this.failAssignmentMode = mode;
    if (mode === 'same') {
      this.failSelectedUserId = this.failDialogTask?.assignedTo || '';
    }
    if (mode === 'other' && (!this.failSelectedUserId || this.failSelectedUserId === this.failDialogTask?.assignedTo)) {
      this.failSelectedUserId = this.failOtherStaffOptions[0]?.staffUserId || '';
    }
    if (mode === 'unassigned') {
      this.failSelectedUserId = '';
    }
  }

  selectFailStaff(userId: string) {
    if (!this.failOtherStaffOptions.some(user => user.staffUserId === userId)) return;
    this.failAssignmentMode = 'other';
    this.failSelectedUserId = userId;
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
        if (this.failDialogTask && this.failAssignmentMode === 'other') {
          const selectedStillAvailable = this.failOtherStaffOptions.some(user => user.staffUserId === this.failSelectedUserId);
          this.failSelectedUserId = selectedStillAvailable ? this.failSelectedUserId : this.failOtherStaffOptions[0]?.staffUserId || '';
          if (!this.failSelectedUserId) {
            this.failAssignmentMode = this.failDialogTask.assignedTo ? 'same' : 'unassigned';
          }
        }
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

  private registerShellFilters(): void {
    const config = this.tasksShellFilterConfig();
    if (this.unregisterShellFilters) {
      this.shellFilters.update(config);
      return;
    }

    this.unregisterShellFilters = this.shellFilters.register(config);
  }

  private tasksShellFilterConfig(): ShellTopFilterConfig {
    return {
      screenId: 'housekeeping-room-cleaning-tasks',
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
          id: 'taskDate',
          label: this.t('housekeeping.taskDate', 'Task Date'),
          type: 'date',
          width: 'sm',
          disabled: this.overdueOnly,
        },
        {
          id: 'taskType',
          label: this.t('housekeeping.taskType', 'Task Type'),
          type: 'select',
          options: this.taskTypeOptions(),
        },
        {
          id: 'taskStatus',
          label: this.t('common.status', 'Status'),
          type: 'select',
          options: this.taskStatusOptions(),
        },
        {
          id: 'priority',
          label: this.t('housekeeping.priority', 'Priority'),
          type: 'select',
          options: this.priorityOptions(),
        },
        {
          id: 'overdueOnly',
          label: this.t('housekeeping.overdueOnly', 'Overdue only'),
          type: 'select',
          options: [
            { label: this.t('housekeeping.allDueDates', 'All due dates'), value: '' },
            { label: this.t('housekeeping.overdueOnly', 'Overdue only'), value: 'true' },
          ],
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
      taskDate: this.taskDate,
      taskType: this.taskType,
      taskStatus: this.taskStatus,
      priority: this.priority,
      overdueOnly: this.overdueOnly ? 'true' : '',
    };
  }

  private applyShellFilters(values: ShellTopFilterValues): void {
    const previousHotelId = this.hotelId;
    this.hotelId = values['hotelId'] || '';
    this.roomId = values['roomId'] || '';
    this.taskDate = values['taskDate'] || '';
    this.taskType = values['taskType'] || '';
    this.taskStatus = values['taskStatus'] || '';
    this.priority = values['priority'] || '';
    this.setOverdueOnly(values['overdueOnly'] === 'true');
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

  private taskTypeOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...this.taskTypes.map(type => ({ label: this.taskTypeLabel(type), value: type })),
    ];
  }

  private taskStatusOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...this.taskStatuses.map(status => ({ label: this.statusLabel(status), value: status })),
    ];
  }

  private priorityOptions(): ShellTopFilterOption[] {
    return [
      { label: this.t('common.all', 'All'), value: '' },
      ...this.priorities.map(priority => ({ label: this.priorityLabel(priority), value: priority })),
    ];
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
