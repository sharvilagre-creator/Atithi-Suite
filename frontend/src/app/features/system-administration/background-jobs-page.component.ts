import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { BackgroundJob, BackgroundJobRun } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-background-jobs-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>{{ t('nav.background-jobs', 'Background Jobs') }}</h4>
        <button type="button" class="btn btn-sm btn-outline-primary" (click)="load()">{{ t('common.refresh', 'Refresh') }}</button>
      </div>

      @if (errorMessage) {
        <p class="system-admin-error" role="alert">{{ errorMessage }}</p>
      }

      <div class="system-admin-metrics" [attr.aria-label]="t('systemAdmin.backgroundJobs.summaryAria', 'Background job status summary')">
        <div class="system-admin-metric">
          <span>{{ t('systemAdmin.metric.total', 'Total') }}</span>
          <strong>{{ jobs.length }}</strong>
        </div>
        <div class="system-admin-metric">
          <span>{{ t('systemAdmin.metric.healthy', 'Healthy') }}</span>
          <strong>{{ countByStatus(['Healthy', 'Succeeded', 'Queued']) }}</strong>
        </div>
        <div class="system-admin-metric attention">
          <span>{{ t('systemAdmin.metric.needsAttention', 'Needs Attention') }}</span>
          <strong>{{ countByStatus(['Degraded', 'Unhealthy', 'Failed', 'Unknown']) }}</strong>
        </div>
        <div class="system-admin-metric attention">
          <span>{{ t('systemAdmin.metric.missing', 'Missing') }}</span>
          <strong>{{ missingRequiredJobs().length }}</strong>
        </div>
      </div>

      @if (missingRequiredJobs().length > 0) {
        <p class="system-admin-error" role="alert">{{ t('systemAdmin.backgroundJobs.missingRequired', 'Missing required jobs: {jobs}', { jobs: missingRequiredJobs().join(', ') }) }}</p>
      }

      <div class="system-admin-table-wrap">
        <table class="system-admin-table">
          <thead>
            <tr>
              <th>{{ t('systemAdmin.column.job', 'Job') }}</th>
              <th>{{ t('systemAdmin.column.health', 'Health') }}</th>
              <th>{{ t('systemAdmin.column.heartbeat', 'Heartbeat') }}</th>
              <th>{{ t('systemAdmin.column.lastRun', 'Last Run') }}</th>
              <th>{{ t('systemAdmin.column.schedule', 'Schedule') }}</th>
              <th>{{ t('systemAdmin.column.duration', 'Duration') }}</th>
              <th>{{ t('systemAdmin.column.lastError', 'Last Error') }}</th>
              <th>{{ t('common.actions', 'Actions') }}</th>
            </tr>
          </thead>
          <tbody>
            @for (job of jobs; track job.jobName) {
              <tr [class.selected-row]="selectedJob === job.jobName">
                <td>
                  <strong>{{ job.displayName || job.jobName }}</strong>
                  <span class="system-admin-muted">{{ job.jobName }}</span>
                </td>
                <td>
                  <span class="status-pill" [class.off]="!job.isEnabled" [class.warn]="isAttentionStatus(job)" [class.running]="job.status === 'Running'">
                    {{ job.isEnabled ? statusLabel(healthLabel(job)) : t('systemAdmin.status.disabled', 'Disabled') }}
                  </span>
                </td>
                <td>
                  {{ job.lastHeartbeatOnUtc ? (job.lastHeartbeatOnUtc | date: 'short') : '-' }}
                  @if (job.heartbeatMessage) {
                    <span class="system-admin-muted">{{ job.heartbeatMessage }}</span>
                  }
                </td>
                <td>
                  {{ job.lastRunOnUtc ? (job.lastRunOnUtc | date: 'short') : '-' }}
                  @if (job.lastRunStatus) {
                    <span class="system-admin-muted">{{ job.lastRunStatus }}</span>
                  }
                </td>
                <td>{{ job.scheduleExpression || job.nextRunOnUtc || '-' }}</td>
                <td>{{ formatDuration(job.durationMs) }}</td>
                <td>{{ job.errorMessage || '-' }}</td>
                <td class="system-admin-actions job-actions">
                  <button
                    type="button"
                    class="job-action job-action-primary"
                    [title]="t('systemAdmin.backgroundJobs.queueRunTitle', 'Queue a manual run')"
                    [attr.aria-label]="t('systemAdmin.backgroundJobs.queueRunFor', 'Queue a manual run for {name}', { name: jobLabel(job) })"
                    (click)="runNow(job)"
                    [disabled]="!job.canRunNow || isActionPending(job, 'run')">
                    {{ isActionPending(job, 'run') ? t('systemAdmin.action.queueing', 'Queueing') : t('systemAdmin.action.queueRun', 'Queue run') }}
                  </button>
                  <button
                    type="button"
                    class="job-action"
                    [title]="t('systemAdmin.backgroundJobs.queueRetryTitle', 'Queue a retry')"
                    [attr.aria-label]="t('systemAdmin.backgroundJobs.queueRetryFor', 'Queue a retry for {name}', { name: jobLabel(job) })"
                    (click)="retry(job)"
                    [disabled]="!job.canRetry || isActionPending(job, 'retry')">
                    {{ isActionPending(job, 'retry') ? t('systemAdmin.action.queueing', 'Queueing') : t('systemAdmin.action.queueRetry', 'Queue retry') }}
                  </button>
                  <button
                    type="button"
                    class="job-action"
                    [title]="job.isEnabled ? t('systemAdmin.backgroundJobs.disableRunsTitle', 'Disable scheduled runs') : t('systemAdmin.backgroundJobs.enableRunsTitle', 'Enable scheduled runs')"
                    [attr.aria-label]="job.isEnabled ? t('systemAdmin.backgroundJobs.disableRunsFor', 'Disable scheduled runs for {name}', { name: jobLabel(job) }) : t('systemAdmin.backgroundJobs.enableRunsFor', 'Enable scheduled runs for {name}', { name: jobLabel(job) })"
                    (click)="setEnabled(job, !job.isEnabled)"
                    [disabled]="isActionPending(job, 'toggle')">
                    {{ isActionPending(job, 'toggle') ? t('common.saving', 'Saving...') : (job.isEnabled ? t('systemAdmin.action.disable', 'Disable') : t('systemAdmin.action.enable', 'Enable')) }}
                  </button>
                  <button
                    type="button"
                    class="job-action"
                    [title]="t('systemAdmin.backgroundJobs.viewRunHistory', 'View run history')"
                    [attr.aria-label]="t('systemAdmin.backgroundJobs.viewRunHistoryFor', 'View run history for {name}', { name: jobLabel(job) })"
                    (click)="viewLogs(job)">
                    {{ t('systemAdmin.action.viewLogs', 'View logs') }}
                  </button>
                  @if (resolutionLink(job); as link) {
                    <a class="job-action job-action-link" [routerLink]="link.route" [queryParams]="link.queryParams" [title]="t('systemAdmin.backgroundJobs.resolveRelatedWork', 'Resolve related work')">{{ t('systemAdmin.action.resolve', 'Resolve') }}</a>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="8">{{ t('systemAdmin.backgroundJobs.empty', 'No jobs found.') }}</td></tr>
            }
          </tbody>
        </table>
      </div>

      @if (selectedJob) {
        <section class="system-admin-subsection">
          <h5>{{ t('systemAdmin.backgroundJobs.logsTitle', '{job} Logs', { job: selectedJob }) }}</h5>
          <div class="system-admin-table-wrap">
            <table class="system-admin-table">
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
                    <td>{{ run.startedOnUtc | date: 'short' }}</td>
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
              [pageSizeOptions]="[10, 20, 50]"
              [enableExport]="false"
              (page)="changeRunPage($event)"
            />
          </div>
        </section>
      }
    </section>
  `,
  styles: [`
    :host .job-actions {
      align-items: center;
      min-width: 320px;
    }

    :host .job-action,
    :host .job-action-link {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      min-width: 76px;
      min-height: 30px;
      border-radius: 6px;
      line-height: 1;
      text-decoration: none;
    }

    :host .job-action-primary {
      border-color: #0f6b78;
      background: #e6f6f8;
      color: #063b44;
    }

    :host .job-action-link {
      border: 1px solid #cbd5e1;
      background: #fff;
      color: #0b3c70;
      font-size: 12px;
      font-weight: 800;
      padding: 0 10px;
      white-space: nowrap;
    }

    :host .job-action-link:hover {
      border-color: #0f6b78;
      background: #eef8fa;
      color: #063b44;
    }
  `],
})
export class BackgroundJobsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  private readonly translations = inject(TranslationService);
  private readonly requiredJobNames = [
    'BookingHoldExpiryJob',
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
  ];

  jobs: BackgroundJob[] = [];
  runs: BackgroundJobRun[] = [];
  selectedJob = '';
  runPage = 1;
  runPageSize = 10;
  runTotalCount = 0;
  errorMessage = '';
  private readonly pendingActions = new Set<string>();

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.listBackgroundJobs().subscribe({
      next: jobs => {
        this.jobs = jobs;
        const selected = jobs.find(job => job.jobName === this.selectedJob) ?? jobs[0];
        if (selected) {
          this.viewLogs(selected);
        } else {
          this.runs = [];
          this.selectedJob = '';
        }
      },
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  viewLogs(job: BackgroundJob, preservePage = false) {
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
    const job = this.jobs.find(item => item.jobName === this.selectedJob);
    if (job) this.viewLogs(job, true);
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
    if (this.isActionPending(job, 'retry')) return;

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
      },
      error: error => {
        this.setActionPending(job, 'toggle', false);
        this.errorMessage = this.api.standardErrorMessage(error);
      },
    });
  }

  countByStatus(statuses: string[]) {
    const allowed = new Set(statuses.map(status => status.toLowerCase()));
    return this.jobs.filter(job => allowed.has((job.status || '').toLowerCase())).length;
  }

  missingRequiredJobs() {
    const present = new Set(this.jobs.map(job => job.jobName));
    return this.requiredJobNames.filter(jobName => !present.has(jobName));
  }

  healthLabel(job: BackgroundJob) {
    return job.heartbeatStatus || job.status || 'Unknown';
  }

  statusLabel(status: string | null | undefined) {
    if (!status) return '-';
    const key = status.replace(/([a-z])([A-Z])/g, '$1-$2').toLowerCase();
    return this.t(`systemAdmin.status.${key}`, status);
  }

  jobLabel(job: BackgroundJob) {
    return job.displayName || job.jobName;
  }

  isAttentionStatus(job: BackgroundJob) {
    return ['degraded', 'unhealthy', 'failed', 'unknown'].includes(this.healthLabel(job).toLowerCase());
  }

  isRunAttentionStatus(run: BackgroundJobRun) {
    return ['failed', 'cancelled', 'skipped'].includes(run.status.toLowerCase());
  }

  formatDuration(durationMs: number | null | undefined) {
    if (durationMs === null || durationMs === undefined) return '-';
    if (durationMs < 1000) return `${durationMs} ms`;
    if (durationMs < 60000) return `${(durationMs / 1000).toFixed(1)} s`;
    return `${Math.round(durationMs / 60000)} min`;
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

  private refreshSelected(job: BackgroundJob) {
    this.selectedJob = job.jobName;
    this.load();
  }

  isActionPending(job: BackgroundJob, action: 'run' | 'retry' | 'toggle') {
    return this.pendingActions.has(this.actionKey(job, action));
  }

  private setActionPending(job: BackgroundJob, action: 'run' | 'retry' | 'toggle', isPending: boolean) {
    const key = this.actionKey(job, action);
    if (isPending) {
      this.pendingActions.add(key);
    } else {
      this.pendingActions.delete(key);
    }
  }

  private actionKey(job: BackgroundJob, action: 'run' | 'retry' | 'toggle') {
    return `${job.jobName}:${action}`;
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
