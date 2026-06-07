import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import type { BackgroundJob, BackgroundJobRun } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

type JobAction = 'run' | 'retry' | 'toggle';
type FilterMode = 'all' | 'enabled' | 'disabled' | 'healthy' | 'attention' | 'provider' | 'finance' | 'reminder';

interface FilterOption {
  readonly value: FilterMode;
  readonly label: string;
}

@Component({
  selector: 'app-background-jobs-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar job-toolbar">
        <h4>{{ t('nav.background-jobs', 'Background Jobs') }}</h4>
        <span class="system-admin-muted">{{ t('systemAdmin.backgroundJobs.showing', 'Showing {shown} of {total}', { shown: filteredJobs().length, total: jobs.length }) }}</span>
        <span class="job-timezone-label" [title]="localTimeZoneId()">{{ t('systemAdmin.backgroundJobs.timesIn', 'Times in {timeZone}', { timeZone: localTimeZoneLabel() }) }}</span>
        <button type="button" class="btn btn-sm btn-outline-primary" (click)="load()">{{ t('common.refresh', 'Refresh') }}</button>
      </div>

      @if (errorMessage) {
        <p class="system-admin-error" role="alert">{{ errorMessage }}</p>
      }

      <div class="system-admin-metrics job-metrics" [attr.aria-label]="t('systemAdmin.backgroundJobs.summaryAria', 'Background job status summary')">
        <button type="button" class="system-admin-metric metric-button" [class.active]="filterMode === 'all'" (click)="setFilter('all')">
          <span>{{ t('systemAdmin.metric.total', 'Total') }}</span>
          <strong>{{ jobs.length }}</strong>
        </button>
        <button type="button" class="system-admin-metric metric-button" [class.active]="filterMode === 'enabled'" (click)="setFilter('enabled')">
          <span>{{ t('systemAdmin.metric.enabled', 'Enabled') }}</span>
          <strong>{{ countForFilter('enabled') }}</strong>
        </button>
        <button type="button" class="system-admin-metric metric-button" [class.active]="filterMode === 'healthy'" (click)="setFilter('healthy')">
          <span>{{ t('systemAdmin.metric.healthy', 'Healthy') }}</span>
          <strong>{{ countForFilter('healthy') }}</strong>
        </button>
        <button type="button" class="system-admin-metric metric-button attention" [class.active]="filterMode === 'attention'" (click)="setFilter('attention')">
          <span>{{ t('systemAdmin.metric.needsAttention', 'Needs Attention') }}</span>
          <strong>{{ countForFilter('attention') }}</strong>
        </button>
        <button type="button" class="system-admin-metric metric-button" [class.active]="filterMode === 'disabled'" (click)="setFilter('disabled')">
          <span>{{ t('systemAdmin.metric.disabled', 'Disabled') }}</span>
          <strong>{{ countForFilter('disabled') }}</strong>
        </button>
        <div class="system-admin-metric">
          <span>{{ t('systemAdmin.metric.missing', 'Missing') }}</span>
          <strong>{{ missingRequiredJobs().length }}</strong>
        </div>
      </div>

      @if (missingRequiredJobs().length > 0) {
        <p class="system-admin-error" role="alert">{{ t('systemAdmin.backgroundJobs.missingRequired', 'Missing required jobs: {jobs}', { jobs: missingRequiredJobs().join(', ') }) }}</p>
      }

      <div class="system-admin-toolbar job-filter-bar">
        <label class="job-filter-control">
          <span>{{ t('common.search', 'Search') }}</span>
          <input
            type="search"
            [(ngModel)]="searchTerm"
            [placeholder]="t('systemAdmin.backgroundJobs.searchPlaceholder', 'Job name or message')"
            (ngModelChange)="ensureSelectedJobVisible()"
          />
        </label>
        <label class="job-filter-control">
          <span>{{ t('common.filter', 'Filter') }}</span>
          <select [(ngModel)]="filterMode" (ngModelChange)="ensureSelectedJobVisible()">
            @for (option of filterOptions; track option.value) {
              <option [value]="option.value">{{ option.label }}</option>
            }
          </select>
        </label>
      </div>

      <div class="system-admin-table-wrap">
        <table class="system-admin-table job-table">
          <thead>
            <tr>
              <th>{{ t('systemAdmin.column.job', 'Job') }}</th>
              <th>{{ t('common.status', 'Status') }}</th>
              <th>{{ t('systemAdmin.column.health', 'Health') }}</th>
              <th>{{ t('systemAdmin.column.heartbeat', 'Heartbeat') }}</th>
              <th>{{ t('systemAdmin.column.lastRun', 'Last Run') }}</th>
              <th>{{ t('systemAdmin.column.nextRun', 'Next Run') }}</th>
              <th>{{ t('systemAdmin.column.schedule', 'Schedule') }}</th>
              <th>{{ t('systemAdmin.column.duration', 'Duration') }}</th>
              <th>{{ t('systemAdmin.column.lastError', 'Last Error') }}</th>
              <th>{{ t('common.actions', 'Actions') }}</th>
            </tr>
          </thead>
          <tbody>
            @for (job of filteredJobs(); track job.jobName) {
              <tr
                class="job-row"
                [class.selected-row]="selectedJob === job.jobName"
                tabindex="0"
                (click)="selectJob(job)"
                (keydown.enter)="selectJob(job)"
                (keydown.space)="selectJob(job); $event.preventDefault()">
                <td>
                  <strong>{{ job.displayName || job.jobName }}</strong>
                  <span class="system-admin-muted">{{ job.jobName }}</span>
                  <span class="job-category">{{ jobCategoryLabel(job) }}</span>
                </td>
                <td>
                  <span class="status-pill" [class.off]="!job.isEnabled">{{ job.isEnabled ? t('systemAdmin.status.enabled', 'Enabled') : t('systemAdmin.status.disabled', 'Disabled') }}</span>
                </td>
                <td>
                  <span class="status-pill" [ngClass]="healthClass(job)">
                    {{ statusLabel(healthDisplay(job)) }}
                  </span>
                </td>
                <td>
                  <span [title]="formatFullDateTime(job.lastHeartbeatOnUtc)">{{ formatCompactDateTime(job.lastHeartbeatOnUtc) }}</span>
                  @if (job.heartbeatMessage) {
                    <span class="system-admin-muted job-message">{{ job.heartbeatMessage }}</span>
                  }
                </td>
                <td>
                  <span [title]="formatFullDateTime(job.lastRunOnUtc)">{{ formatCompactDateTime(job.lastRunOnUtc) }}</span>
                  @if (job.lastRunStatus) {
                    <span class="system-admin-muted">{{ statusLabel(job.lastRunStatus) }}</span>
                  }
                </td>
                <td>
                  <span [class.job-date-attention]="isOverdue(job)" [title]="formatFullDateTime(job.nextRunOnUtc)">{{ formatCompactDateTime(job.nextRunOnUtc) }}</span>
                </td>
                <td>
                  <span [title]="rawSchedule(job)">{{ displaySchedule(job) }}</span>
                  @if (rawSchedule(job) && rawSchedule(job) !== displaySchedule(job)) {
                    <span class="system-admin-muted">{{ rawSchedule(job) }}</span>
                  }
                </td>
                <td>{{ formatDuration(job.durationMs) }}</td>
                <td class="job-error-cell">{{ job.errorMessage || '-' }}</td>
                <td class="system-admin-actions job-actions" (click)="$event.stopPropagation()">
                  <button
                    type="button"
                    class="job-action job-action-primary"
                    [title]="t('systemAdmin.backgroundJobs.runNowTitle', 'Run this job now')"
                    [attr.aria-label]="t('systemAdmin.backgroundJobs.runNowFor', 'Run {name} now', { name: jobLabel(job) })"
                    (click)="runNow(job)"
                    [disabled]="!job.canRunNow || isActionPending(job, 'run')">
                    {{ isActionPending(job, 'run') ? t('systemAdmin.action.queueing', 'Queuing...') : t('systemAdmin.action.runNow', 'Run now') }}
                  </button>
                  <select
                    class="job-action-menu"
                    [attr.aria-label]="t('systemAdmin.backgroundJobs.moreActionsFor', 'More actions for {name}', { name: jobLabel(job) })"
                    (change)="handleActionSelect(job, $event)">
                    <option value="">{{ t('common.more', 'More') }}</option>
                    <option value="retry" [disabled]="!canRetryJob(job) || isActionPending(job, 'retry')">{{ t('systemAdmin.action.retryFailedRun', 'Retry failed run') }}</option>
                    <option value="details">{{ t('systemAdmin.action.viewDetails', 'View details') }}</option>
                    <option value="toggle" [disabled]="isActionPending(job, 'toggle')">{{ job.isEnabled ? t('systemAdmin.action.disableSchedule', 'Disable schedule') : t('systemAdmin.action.enableSchedule', 'Enable schedule') }}</option>
                    @if (resolutionLink(job)) {
                      <option value="resolve">{{ t('systemAdmin.action.resolve', 'Resolve') }}</option>
                    }
                  </select>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="10">{{ t('systemAdmin.backgroundJobs.empty', 'No jobs found.') }}</td></tr>
            }
          </tbody>
        </table>
      </div>

      @if (selectedJobDetail(); as job) {
        <section class="system-admin-subsection job-details-panel">
          <div class="job-details-header">
            <div>
              <h5>{{ jobLabel(job) }}</h5>
              <span class="system-admin-muted">{{ job.jobName }}</span>
            </div>
            <div class="job-details-status">
              <span class="status-pill" [class.off]="!job.isEnabled">{{ job.isEnabled ? t('systemAdmin.status.enabled', 'Enabled') : t('systemAdmin.status.disabled', 'Disabled') }}</span>
              <span class="status-pill" [ngClass]="healthClass(job)">{{ statusLabel(healthDisplay(job)) }}</span>
            </div>
          </div>

          <dl class="job-detail-grid">
            <div>
              <dt>{{ t('systemAdmin.column.schedule', 'Schedule') }}</dt>
              <dd>{{ displaySchedule(job) }}</dd>
            </div>
            <div>
              <dt>{{ t('systemAdmin.column.nextRun', 'Next Run') }}</dt>
              <dd [class.job-date-attention]="isOverdue(job)" [title]="formatFullDateTime(job.nextRunOnUtc)">{{ formatDetailDateTime(job.nextRunOnUtc) }}</dd>
            </div>
            <div>
              <dt>{{ t('systemAdmin.column.lastHeartbeat', 'Last Heartbeat') }}</dt>
              <dd [title]="formatFullDateTime(job.lastHeartbeatOnUtc)">{{ formatDetailDateTime(job.lastHeartbeatOnUtc) }}</dd>
            </div>
            <div>
              <dt>{{ t('systemAdmin.column.lastRun', 'Last Run') }}</dt>
              <dd [title]="formatFullDateTime(job.lastRunOnUtc)">{{ formatDetailDateTime(job.lastRunOnUtc) }}</dd>
            </div>
            <div>
              <dt>{{ t('systemAdmin.column.duration', 'Duration') }}</dt>
              <dd>{{ formatDuration(job.durationMs) }}</dd>
            </div>
            <div>
              <dt>{{ t('systemAdmin.column.concurrency', 'Concurrency') }}</dt>
              <dd>{{ job.concurrencyPolicy || '-' }}</dd>
            </div>
            <div>
              <dt>{{ t('systemAdmin.column.maxRetries', 'Max Retries') }}</dt>
              <dd>{{ job.maxRetryCount }}</dd>
            </div>
            <div>
              <dt>{{ t('systemAdmin.column.category', 'Category') }}</dt>
              <dd>{{ jobCategoryLabel(job) }}</dd>
            </div>
          </dl>

          <div class="job-detail-block">
            <strong>{{ t('systemAdmin.column.heartbeat', 'Heartbeat') }}</strong>
            <p>{{ job.heartbeatMessage || '-' }}</p>
          </div>

          <div class="job-detail-block">
            <strong>{{ t('systemAdmin.backgroundJobs.configKeys', 'Config Keys') }}</strong>
            <div class="job-config-key-list">
              @for (key of configKeys(job); track key) {
                <code>{{ key }}</code>
              }
            </div>
          </div>

          @if (job.errorMessage) {
            <div class="job-detail-block attention">
              <strong>{{ t('systemAdmin.column.lastError', 'Last Error') }}</strong>
              <p>{{ job.errorMessage }}</p>
            </div>
          }

          <div class="job-runs-header">
            <h5>{{ t('systemAdmin.backgroundJobs.recentRuns', 'Recent Runs') }}</h5>
            <span class="system-admin-muted">{{ t('systemAdmin.backgroundJobs.recentRunsFor', 'Last {count} records for {job}', { count: runPageSize, job: job.jobName }) }}</span>
          </div>

          <div class="system-admin-table-wrap">
            <table class="system-admin-table job-run-table">
              <thead>
                <tr>
                  <th>{{ t('systemAdmin.column.started', 'Started') }}</th>
                  <th>{{ t('systemAdmin.column.trigger', 'Trigger') }}</th>
                  <th>{{ t('common.status', 'Status') }}</th>
                  <th>{{ t('systemAdmin.column.duration', 'Duration') }}</th>
                  <th>{{ t('common.error', 'Error') }}</th>
                </tr>
              </thead>
              <tbody>
                @for (run of runs; track run.id) {
                  <tr>
                    <td [title]="formatFullDateTime(run.startedOnUtc)">{{ formatCompactDateTime(run.startedOnUtc) }}</td>
                    <td>{{ run.triggerType }}</td>
                    <td><span class="status-pill" [class.warn]="isRunAttentionStatus(run)" [class.running]="run.status === 'Running'">{{ statusLabel(run.status) }}</span></td>
                    <td>{{ formatDuration(run.durationMs) }}</td>
                    <td>{{ run.errorMessage || '-' }}</td>
                  </tr>
                } @empty {
                  <tr><td colspan="5">{{ t('systemAdmin.backgroundJobs.noRuns', 'No runs found.') }}</td></tr>
                }
              </tbody>
            </table>
            <app-amenity-pager
              [length]="runTotalCount"
              [pageIndex]="runPage - 1"
              [pageSize]="runPageSize"
              [pageSizeOptions]="[5, 10, 20]"
              [enableExport]="false"
              (page)="changeRunPage($event)"
            />
          </div>
        </section>
      }
    </section>
  `,
  styles: [`
    :host .job-toolbar {
      justify-content: flex-start;
    }

    :host .job-timezone-label {
      display: inline-flex;
      align-items: center;
      min-height: 24px;
      border: 1px solid #d6e0eb;
      border-radius: 999px;
      background: #fff;
      color: #40566f;
      padding: 0 8px;
      font-size: 12px;
      font-weight: 800;
    }

    :host .job-metrics {
      grid-template-columns: repeat(auto-fit, minmax(130px, 1fr));
    }

    :host .job-metrics .system-admin-metric {
      min-height: 54px;
      padding: 8px 10px;
    }

    :host .metric-button {
      width: 100%;
      text-align: left;
      cursor: pointer;
      border-radius: 6px;
    }

    :host .metric-button.active {
      border-color: #0f6b78;
      background: #eef8fa;
      box-shadow: inset 0 3px 0 #0f6b78;
    }

    :host .job-filter-bar {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 8px 10px;
    }

    :host .job-filter-control {
      display: grid;
      gap: 4px;
      min-width: min(180px, 100%);
      color: #475569;
      font-size: 12px;
      font-weight: 800;
    }

    :host .job-filter-control input,
    :host .job-filter-control select {
      min-height: 32px;
    }

    :host .job-table {
      min-width: 1320px;
    }

    :host .job-row {
      cursor: pointer;
    }

    :host .job-row:focus {
      outline: 2px solid #0f6b78;
      outline-offset: -2px;
    }

    :host .job-category {
      display: inline-flex;
      width: fit-content;
      margin-top: 6px;
      border: 1px solid #d6e0eb;
      border-radius: 999px;
      padding: 2px 7px;
      color: #40566f;
      background: #f8fafc;
      font-size: 11px;
      font-weight: 800;
      line-height: 1.2;
    }

    :host .job-message {
      max-width: 280px;
    }

    :host .job-error-cell {
      max-width: 230px;
      overflow-wrap: anywhere;
    }

    :host .job-date-attention {
      color: #b42318;
      font-weight: 800;
    }

    :host .job-actions {
      align-items: center;
      min-width: 190px;
    }

    :host .job-action,
    :host .job-action-menu {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 82px;
      min-height: 32px;
      border-radius: 6px;
      line-height: 1;
      text-decoration: none;
    }

    :host .job-action-primary {
      border-color: #0f6b78;
      background: #e6f6f8;
      color: #063b44;
    }

    :host .job-action-menu {
      width: 112px;
      border: 1px solid #cbd5e1;
      background: #fff;
      color: #0b3c70;
      font-size: 12px;
      font-weight: 800;
      padding: 0 8px;
    }

    :host .status-pill.severe {
      background: #fee4e2;
      color: #b42318;
    }

    :host .status-pill.waiting {
      background: #eef2ff;
      color: #3730a3;
    }

    :host .status-pill.stale {
      background: #fff1f2;
      color: #be123c;
    }

    :host .job-details-panel {
      gap: 10px;
      padding: 10px 12px;
    }

    :host .job-details-header,
    :host .job-runs-header {
      display: flex;
      justify-content: space-between;
      gap: 12px;
      flex-wrap: wrap;
      align-items: flex-start;
    }

    :host .job-details-status {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
    }

    :host .job-detail-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
      gap: 12px 18px;
      margin: 0;
      border-top: 1px solid #e3ebf3;
      border-bottom: 1px solid #e3ebf3;
      padding: 10px 0;
    }

    :host .job-detail-grid div {
      min-width: 0;
    }

    :host .job-detail-grid dt {
      margin: 0 0 4px;
      color: #64748b;
      font-size: 11px;
      font-weight: 800;
      text-transform: uppercase;
    }

    :host .job-detail-grid dd {
      margin: 0;
      color: #0b2038;
      font-size: 13px;
      font-weight: 700;
      overflow-wrap: anywhere;
    }

    :host .job-detail-block {
      display: grid;
      gap: 6px;
      border-top: 1px solid #e3ebf3;
      padding-top: 10px;
    }

    :host .job-detail-block strong {
      color: #0b2038;
      font-size: 12px;
      text-transform: uppercase;
    }

    :host .job-detail-block p {
      margin: 0;
      color: #40566f;
      overflow-wrap: anywhere;
    }

    :host .job-detail-block.attention {
      border-color: #fecaca;
      color: #b42318;
    }

    :host .job-config-key-list {
      display: flex;
      gap: 6px;
      flex-wrap: wrap;
    }

    :host .job-config-key-list code {
      border: 1px solid #d6e0eb;
      border-radius: 6px;
      background: #f8fafc;
      color: #0b3c70;
      padding: 4px 6px;
      font-size: 12px;
    }

    :host .job-run-table {
      min-width: 760px;
    }

    @media (max-width: 720px) {
      :host .job-filter-control,
      :host .job-filter-bar input,
      :host .job-filter-bar select {
        width: 100%;
      }

      :host .job-details-header,
      :host .job-runs-header {
        display: grid;
      }
    }
  `],
})
export class BackgroundJobsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  private readonly translations = inject(TranslationService);
  private readonly router = inject(Router);
  private readonly timeFormatter = new Intl.DateTimeFormat(undefined, {
    hour: 'numeric',
    hour12: true,
    minute: '2-digit',
  });
  private readonly dayFormatter = new Intl.DateTimeFormat(undefined, {
    day: 'numeric',
    month: 'short',
  });
  private readonly detailDateFormatter = new Intl.DateTimeFormat(undefined, {
    day: 'numeric',
    hour: 'numeric',
    hour12: true,
    minute: '2-digit',
    month: 'short',
    year: 'numeric',
  });
  private readonly fullDateFormatter = new Intl.DateTimeFormat(undefined, {
    day: 'numeric',
    hour: 'numeric',
    hour12: true,
    minute: '2-digit',
    month: 'short',
    second: '2-digit',
    timeZoneName: 'short',
    year: 'numeric',
  });

  private readonly requiredJobNames = [
    'BookingHoldExpiryJob',
    'RoomBlockExpiryJob',
    'NotificationDispatchJob',
    'NotificationRetryJob',
    'CheckInReminderJob',
    'CheckoutReminderJob',
    'PaymentReminderJob',
    'DailyManagerSummaryJob',
    'HousekeepingOverdueTaskJob',
    'MaintenanceOverdueRequestJob',
    'ReportAggregationJob',
    'DatabaseCleanupJob',
    'CashierShiftOverdueJob',
    'AccountingPostingWorker',
    'AgodaBookingPollJob',
    'AgodaTokenRefreshJob',
    'ExpediaReservationPullJob',
    'OtaAriSyncWorker',
    'OtaAriRetryJob',
    'OtaAriReconciliationJob',
    'GoMmtBookingPullJob',
    'GoMmtPaymentStatusSyncJob',
    'GoMmtSettlementSyncJob',
    'GoMmtInvoiceUploadRetryJob',
    'GoMmtReconciliationJob',
  ];

  jobs: BackgroundJob[] = [];
  runs: BackgroundJobRun[] = [];
  selectedJob = '';
  searchTerm = '';
  filterMode: FilterMode = 'all';
  runPage = 1;
  runPageSize = 5;
  runTotalCount = 0;
  errorMessage = '';
  private readonly pendingActions = new Set<string>();

  get filterOptions(): readonly FilterOption[] {
    return [
      { value: 'all', label: this.t('systemAdmin.filter.allJobs', 'All jobs') },
      { value: 'enabled', label: this.t('systemAdmin.filter.enabled', 'Enabled') },
      { value: 'disabled', label: this.t('systemAdmin.filter.disabled', 'Disabled') },
      { value: 'healthy', label: this.t('systemAdmin.filter.healthy', 'Healthy') },
      { value: 'attention', label: this.t('systemAdmin.filter.needsAttention', 'Needs attention') },
      { value: 'provider', label: this.t('systemAdmin.filter.providerJobs', 'Provider jobs') },
      { value: 'finance', label: this.t('systemAdmin.filter.financeJobs', 'Finance jobs') },
      { value: 'reminder', label: this.t('systemAdmin.filter.reminderJobs', 'Reminder jobs') },
    ];
  }

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.listBackgroundJobs().subscribe({
      next: jobs => {
        this.jobs = jobs;
        const selected = jobs.find(job => job.jobName === this.selectedJob) ?? this.filteredJobs()[0] ?? jobs[0];
        if (selected) {
          this.selectJob(selected, true);
        } else {
          this.runs = [];
          this.selectedJob = '';
        }
      },
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  filteredJobs() {
    const search = this.searchTerm.trim().toLowerCase();
    return this.jobs
      .filter(job => this.matchesFilter(job, this.filterMode))
      .filter(job => {
        if (!search) return true;
        const searchable = [
          job.jobName,
          job.displayName,
          job.description ?? '',
          job.heartbeatMessage ?? '',
          job.errorMessage ?? '',
          this.jobCategoryLabel(job),
        ].join(' ').toLowerCase();
        return searchable.includes(search);
      });
  }

  setFilter(filterMode: FilterMode) {
    this.filterMode = filterMode;
    this.ensureSelectedJobVisible();
  }

  ensureSelectedJobVisible() {
    const rows = this.filteredJobs();
    if (rows.length === 0) {
      return;
    }

    if (!rows.some(job => job.jobName === this.selectedJob)) {
      this.selectJob(rows[0]);
    }
  }

  selectJob(job: BackgroundJob, preservePage = false) {
    if (!preservePage || this.selectedJob !== job.jobName) {
      this.runPage = 1;
    }
    this.selectedJob = job.jobName;
    this.api.listBackgroundJobRuns(job.jobName, { page: this.runPage, pageSize: this.runPageSize }).subscribe({
      next: result => {
        this.runs = result.items;
        this.runTotalCount = result.totalCount;
      },
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  changeRunPage(event: AmenityPageEvent) {
    this.runPage = event.pageIndex + 1;
    this.runPageSize = event.pageSize;
    const job = this.selectedJobDetail();
    if (job) this.selectJob(job, true);
  }

  runNow(job: BackgroundJob) {
    if (this.isActionPending(job, 'run')) return;

    this.setActionPending(job, 'run', true);
    this.api.runBackgroundJobNow(job.jobName, { reason: 'Manual admin run' }).subscribe({
      next: () => {
        this.setActionPending(job, 'run', false);
        this.refreshSelected(job);
      },
      error: error => {
        this.setActionPending(job, 'run', false);
        this.errorMessage = this.api.standardErrorMessage(error);
      },
    });
  }

  retry(job: BackgroundJob) {
    if (this.isActionPending(job, 'retry') || !this.canRetryJob(job)) return;

    const lastFailed = this.selectedJob === job.jobName
      ? this.runs.find(run => run.status === 'Failed')
      : undefined;
    this.setActionPending(job, 'retry', true);
    this.api.retryBackgroundJob(job.jobName, { failedRunId: lastFailed?.id, reason: 'Admin retry' }).subscribe({
      next: () => {
        this.setActionPending(job, 'retry', false);
        this.refreshSelected(job);
      },
      error: error => {
        this.setActionPending(job, 'retry', false);
        this.errorMessage = this.api.standardErrorMessage(error);
      },
    });
  }

  setEnabled(job: BackgroundJob, isEnabled: boolean) {
    if (this.isActionPending(job, 'toggle')) return;

    const confirmed = window.confirm(
      isEnabled
        ? this.t('systemAdmin.backgroundJobs.enableConfirm', 'Enable {name}?', { name: this.jobLabel(job) })
        : this.t('systemAdmin.backgroundJobs.disableConfirm', 'Disable {name}?', { name: this.jobLabel(job) })
    );
    if (!confirmed) return;

    this.setActionPending(job, 'toggle', true);
    this.api.setBackgroundJobEnabled(job.jobName, { isEnabled, reason: isEnabled ? 'Enabled by admin' : 'Disabled by admin' }).subscribe({
      next: updated => {
        this.setActionPending(job, 'toggle', false);
        this.jobs = this.jobs.map(item => item.jobName === updated.jobName ? updated : item);
        if (this.selectedJob === updated.jobName) {
          this.selectedJob = updated.jobName;
        }
      },
      error: error => {
        this.setActionPending(job, 'toggle', false);
        this.errorMessage = this.api.standardErrorMessage(error);
      },
    });
  }

  handleActionSelect(job: BackgroundJob, event: Event) {
    const select = event.target instanceof HTMLSelectElement ? event.target : null;
    const action = select?.value ?? '';
    if (select) select.value = '';

    if (action === 'retry') {
      this.retry(job);
      return;
    }

    if (action === 'details') {
      this.selectJob(job);
      return;
    }

    if (action === 'toggle') {
      this.setEnabled(job, !job.isEnabled);
      return;
    }

    if (action === 'resolve') {
      const link = this.resolutionLink(job);
      if (link) {
        void this.router.navigate(link.route, { queryParams: link.queryParams });
      }
    }
  }

  countForFilter(filterMode: FilterMode) {
    return this.jobs.filter(job => this.matchesFilter(job, filterMode)).length;
  }

  missingRequiredJobs() {
    const present = new Set(this.jobs.map(job => job.jobName));
    return this.requiredJobNames.filter(jobName => !present.has(jobName));
  }

  selectedJobDetail() {
    return this.jobs.find(job => job.jobName === this.selectedJob);
  }

  healthDisplay(job: BackgroundJob) {
    if (!job.isEnabled) return 'Not scheduled';
    if (this.isLongRunning(job)) return 'Long running';
    if (this.isJobRunning(job)) return 'Running';
    if (this.isOverdue(job)) return 'Overdue';
    if (this.isStale(job)) return 'Stale';
    return job.heartbeatStatus || job.status || 'Unknown';
  }

  healthClass(job: BackgroundJob) {
    const health = this.healthDisplay(job).toLowerCase();
    return {
      off: health === 'not scheduled',
      warn: ['degraded', 'unknown', 'waitingforprovider', 'waiting for provider', 'long running'].includes(health),
      severe: ['unhealthy', 'failed', 'overdue'].includes(health),
      running: health === 'running',
      waiting: ['waitingforprovider', 'waiting for provider'].includes(health),
      stale: health === 'stale',
    };
  }

  statusLabel(status: string | null | undefined) {
    if (!status) return '-';
    const key = status.replace(/([a-z])([A-Z])/g, '$1-$2').replace(/\s+/g, '-').toLowerCase();
    return this.t(`systemAdmin.status.${key}`, status);
  }

  jobLabel(job: BackgroundJob) {
    return job.displayName || job.jobName;
  }

  jobCategoryLabel(job: BackgroundJob) {
    if (this.isProviderJob(job)) return this.t('systemAdmin.category.provider', 'Provider');
    if (this.isFinanceJob(job)) return this.t('systemAdmin.category.finance', 'Finance');
    if (this.isReminderJob(job)) return this.t('systemAdmin.category.reminder', 'Reminder');
    if (job.jobName.includes('Cleanup')) return this.t('systemAdmin.category.cleanup', 'Cleanup');
    if (job.jobName.includes('Report')) return this.t('systemAdmin.category.reporting', 'Reporting');
    return this.t('systemAdmin.category.operations', 'Operations');
  }

  canRetryJob(job: BackgroundJob) {
    if (!job.canRetry) return false;
    const statusValues = [job.status, job.lastRunStatus, job.heartbeatStatus]
      .filter((value): value is string => !!value)
      .map(value => value.toLowerCase());
    const selectedFailedRun = this.selectedJob === job.jobName && this.runs.some(run => run.status.toLowerCase() === 'failed');
    return selectedFailedRun || statusValues.includes('failed') || !!job.errorMessage;
  }

  isRunAttentionStatus(run: BackgroundJobRun) {
    return ['failed', 'cancelled', 'skipped'].includes(run.status.toLowerCase());
  }

  isOverdue(job: BackgroundJob) {
    if (!job.isEnabled || !job.nextRunOnUtc || this.isJobRunning(job)) return false;
    const nextRun = this.parseDate(job.nextRunOnUtc);
    if (!nextRun) return false;
    const graceMs = Math.max(2 * 60 * 1000, this.scheduleIntervalMs(job) * 1.5);
    return nextRun.getTime() + graceMs < Date.now();
  }

  isStale(job: BackgroundJob) {
    if (!job.isEnabled || !job.lastHeartbeatOnUtc || this.isJobRunning(job)) return false;
    const heartbeat = this.parseDate(job.lastHeartbeatOnUtc);
    if (!heartbeat) return false;
    const thresholdMs = Math.max(15 * 60 * 1000, this.scheduleIntervalMs(job) * 3);
    return heartbeat.getTime() + thresholdMs < Date.now();
  }

  formatDuration(durationMs: number | null | undefined) {
    if (durationMs === null || durationMs === undefined) return '-';
    if (durationMs < 1000) return `${durationMs} ms`;
    if (durationMs < 60000) return `${(durationMs / 1000).toFixed(1)} s`;
    return `${Math.round(durationMs / 60000)} min`;
  }

  formatCompactDateTime(value: string | null | undefined) {
    const date = this.parseDate(value);
    if (!date) return '-';

    const now = new Date();
    if (this.isSameLocalDay(date, now)) {
      return this.timeFormatter.format(date);
    }

    const yesterday = new Date(now);
    yesterday.setDate(now.getDate() - 1);
    if (this.isSameLocalDay(date, yesterday)) {
      return this.t('systemAdmin.date.yesterdayAt', 'Yesterday, {time}', { time: this.timeFormatter.format(date) });
    }

    const time = this.timeFormatter.format(date);
    if (date.getFullYear() === now.getFullYear()) {
      return `${this.dayFormatter.format(date)}, ${time}`;
    }

    return this.detailDateFormatter.format(date);
  }

  formatDetailDateTime(value: string | null | undefined) {
    const date = this.parseDate(value);
    return date ? `${this.detailDateFormatter.format(date)} ${this.localTimeZoneLabel()}` : '-';
  }

  formatFullDateTime(value: string | null | undefined) {
    const date = this.parseDate(value);
    if (!date) return '-';
    return `${this.fullDateFormatter.format(date)} | UTC ${date.toISOString().replace('.000Z', 'Z')}`;
  }

  localTimeZoneId() {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || this.t('systemAdmin.backgroundJobs.localTime', 'Local time');
  }

  localTimeZoneLabel() {
    const timeZoneId = this.localTimeZoneId();
    if (timeZoneId === 'Asia/Kolkata' || timeZoneId === 'Asia/Calcutta') return 'IST';

    const timeZonePart = new Intl.DateTimeFormat(undefined, { timeZoneName: 'short' })
      .formatToParts(new Date())
      .find(part => part.type === 'timeZoneName')?.value;
    return timeZonePart || timeZoneId.replace(/_/g, ' ');
  }

  displaySchedule(job: BackgroundJob) {
    const raw = this.rawSchedule(job);
    if (!raw) return '-';
    return this.normalizeSchedule(raw);
  }

  rawSchedule(job: BackgroundJob) {
    return (job.scheduleExpression ?? '').trim();
  }

  configKeys(job: BackgroundJob) {
    const keys = [`BackgroundJobs:${job.jobName}:Enabled`];
    if (job.jobName === 'RoomBlockExpiryJob') keys.push('BackgroundJobs:RoomBlockExpiryJob:TimeZoneId');
    if (job.jobName === 'ReportAggregationJob') keys.push('BackgroundJobs:ReportAggregationJob:TimeZoneId', 'BackgroundJobs:ReportAggregationJob:BackfillDays');
    if (job.jobName === 'DatabaseCleanupJob') keys.push('DatabaseCleanup:*');
    if (['CheckInReminderJob', 'CheckoutReminderJob', 'PaymentReminderJob', 'DailyManagerSummaryJob'].includes(job.jobName)) keys.push('OperationalReminders:*');
    if (job.jobName === 'NotificationDispatchJob' || job.jobName === 'NotificationRetryJob') keys.push('Notifications:BatchSize', 'Notifications:ProcessingTimeoutMinutes');
    if (job.jobName === 'AccountingPostingWorker') keys.push('Finance:PostingWorker:BatchSize');
    if (job.jobName === 'CashierShiftOverdueJob') keys.push('Finance:CashierShiftOverdueJob:BatchSize', 'Finance:CashierShiftOverdueJob:Reason');
    if (job.jobName.startsWith('Agoda')) keys.push('Agoda:*');
    if (job.jobName.startsWith('Expedia')) keys.push('Expedia:*');
    if (job.jobName.startsWith('GoMmt')) keys.push('GoMmt:*');
    return keys;
  }

  resolutionLink(job: BackgroundJob) {
    if (job.jobName === 'HousekeepingOverdueTaskJob') {
      return {
        route: ['/admin/housekeeping-maintenance/tasks'],
        queryParams: { overdueOnly: true },
      };
    }

    return null;
  }

  isActionPending(job: BackgroundJob, action: JobAction) {
    return this.pendingActions.has(this.actionKey(job, action));
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  private refreshSelected(job: BackgroundJob) {
    this.selectedJob = job.jobName;
    this.load();
  }

  private matchesFilter(job: BackgroundJob, filterMode: FilterMode) {
    if (filterMode === 'all') return true;
    if (filterMode === 'enabled') return job.isEnabled;
    if (filterMode === 'disabled') return !job.isEnabled;
    if (filterMode === 'healthy') return this.isHealthyJob(job);
    if (filterMode === 'attention') return this.isAttentionJob(job);
    if (filterMode === 'provider') return this.isProviderJob(job);
    if (filterMode === 'finance') return this.isFinanceJob(job);
    if (filterMode === 'reminder') return this.isReminderJob(job);
    return true;
  }

  private isHealthyJob(job: BackgroundJob) {
    const health = this.healthDisplay(job).toLowerCase();
    return job.isEnabled && ['healthy', 'succeeded', 'queued', 'running'].includes(health);
  }

  private isAttentionJob(job: BackgroundJob) {
    const health = this.healthDisplay(job).toLowerCase();
    return job.isEnabled && ['degraded', 'unhealthy', 'failed', 'unknown', 'stale', 'overdue', 'long running', 'waitingforprovider', 'waiting for provider'].includes(health);
  }

  private isProviderJob(job: BackgroundJob) {
    return /Agoda|Expedia|GoMmt|OtaAri|BookingCom/i.test(job.jobName);
  }

  private isFinanceJob(job: BackgroundJob) {
    return /Accounting|Cashier|Finance/i.test(job.jobName);
  }

  private isReminderJob(job: BackgroundJob) {
    return /Reminder|ManagerSummary/i.test(job.jobName);
  }

  private isJobRunning(job: BackgroundJob) {
    return [job.status, job.lastRunStatus]
      .filter((value): value is string => !!value)
      .some(value => value.toLowerCase() === 'running');
  }

  private isLongRunning(job: BackgroundJob) {
    if (!job.isEnabled || !this.isJobRunning(job) || !job.lastRunOnUtc) return false;
    const startedOn = this.parseDate(job.lastRunOnUtc);
    if (!startedOn) return false;
    const thresholdMs = Math.max(10 * 60 * 1000, this.scheduleIntervalMs(job) * 5);
    return startedOn.getTime() + thresholdMs < Date.now();
  }

  private setActionPending(job: BackgroundJob, action: JobAction, isPending: boolean) {
    const key = this.actionKey(job, action);
    if (isPending) {
      this.pendingActions.add(key);
    } else {
      this.pendingActions.delete(key);
    }
  }

  private actionKey(job: BackgroundJob, action: JobAction) {
    return `${job.jobName}:${action}`;
  }

  private parseDate(value: string | null | undefined) {
    if (!value) return null;
    const normalizedValue = this.normalizeUtcTimestamp(value);
    const date = new Date(normalizedValue);
    return Number.isNaN(date.getTime()) ? null : date;
  }

  private normalizeUtcTimestamp(value: string) {
    const trimmed = value.trim();
    const hasExplicitTimeZone = /(?:z|[+-]\d{2}:?\d{2})$/i.test(trimmed);
    const looksLikeDateTime = /^\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}/.test(trimmed);

    return looksLikeDateTime && !hasExplicitTimeZone ? `${trimmed}Z` : trimmed;
  }

  private isSameLocalDay(left: Date, right: Date) {
    return left.getFullYear() === right.getFullYear()
      && left.getMonth() === right.getMonth()
      && left.getDate() === right.getDate();
  }

  private scheduleIntervalMs(job: BackgroundJob) {
    const raw = this.rawSchedule(job);
    const minuteMatch = raw.match(/Every\s+(\d+)\s+minute/i) ?? raw.match(/^\*\/(\d+)\s+/);
    if (minuteMatch) return Number(minuteMatch[1]) * 60 * 1000;
    const secondMatch = raw.match(/Every\s+(\d+)\s+second/i);
    if (secondMatch) return Number(secondMatch[1]) * 1000;
    const hourMatch = raw.match(/Every\s+(\d+)\s+hour/i);
    if (hourMatch) return Number(hourMatch[1]) * 60 * 60 * 1000;
    if (/^0\s+\*\s+\*\s+\*\s+\*$/.test(raw)) return 60 * 60 * 1000;
    if (/^\d+\s+\d+\s+\*\s+\*\s+\*$/.test(raw)) return 24 * 60 * 60 * 1000;
    return 15 * 60 * 1000;
  }

  private normalizeSchedule(value: string) {
    const raw = value.trim().replace(/^['":]+|['"]+$/g, '');
    const everySeconds = raw.match(/^Every\s+60\s+seconds$/i);
    if (everySeconds) return this.t('systemAdmin.schedule.everyOneMinute', 'Every 1 minute');

    const every = raw.match(/^Every\s+\d+\s+(second|seconds|minute|minutes|hour|hours)$/i);
    if (every) return raw;

    const parts = raw.split(/\s+/);
    if (parts.length !== 5) return raw;

    const minuteStep = parts[0].match(/^\*\/(\d+)$/);
    if (minuteStep) {
      const minutes = Number(minuteStep[1]);
      return minutes === 1
        ? this.t('systemAdmin.schedule.everyOneMinute', 'Every 1 minute')
        : this.t('systemAdmin.schedule.everyMinutes', 'Every {minutes} minutes', { minutes });
    }

    if (parts[0] === '0' && parts[1] === '*') {
      return this.t('systemAdmin.schedule.hourly', 'Hourly');
    }

    if (parts[0] === '0' && /^\d+$/.test(parts[1])) {
      const hour = Number(parts[1]);
      const suffix = hour >= 12 ? 'PM' : 'AM';
      const displayHour = hour % 12 === 0 ? 12 : hour % 12;
      return this.t('systemAdmin.schedule.dailyAt', 'Daily at {time}', { time: `${displayHour}:00 ${suffix}` });
    }

    return raw;
  }
}
