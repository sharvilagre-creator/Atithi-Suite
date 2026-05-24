import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { BackgroundJob, BackgroundJobRun } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';

@Component({
  selector: 'app-background-jobs-page',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Background Jobs</h4>
        <button type="button" class="btn btn-sm btn-outline-primary" (click)="load()">Refresh</button>
      </div>

      @if (errorMessage) {
        <p class="system-admin-error" role="alert">{{ errorMessage }}</p>
      }

      <div class="system-admin-metrics" aria-label="Background job status summary">
        <div class="system-admin-metric">
          <span>Total</span>
          <strong>{{ jobs.length }}</strong>
        </div>
        <div class="system-admin-metric">
          <span>Healthy</span>
          <strong>{{ countByStatus(['Healthy', 'Succeeded', 'Queued']) }}</strong>
        </div>
        <div class="system-admin-metric attention">
          <span>Needs Attention</span>
          <strong>{{ countByStatus(['Degraded', 'Unhealthy', 'Failed', 'Unknown']) }}</strong>
        </div>
        <div class="system-admin-metric attention">
          <span>Missing</span>
          <strong>{{ missingRequiredJobs().length }}</strong>
        </div>
      </div>

      @if (missingRequiredJobs().length > 0) {
        <p class="system-admin-error" role="alert">Missing required jobs: {{ missingRequiredJobs().join(', ') }}</p>
      }

      <div class="system-admin-table-wrap">
        <table class="system-admin-table">
          <thead>
            <tr>
              <th>Job</th>
              <th>Health</th>
              <th>Heartbeat</th>
              <th>Last Run</th>
              <th>Schedule</th>
              <th>Duration</th>
              <th>Last Error</th>
              <th>Actions</th>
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
                    {{ job.isEnabled ? healthLabel(job) : 'Disabled' }}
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
                <td class="system-admin-actions">
                  <button type="button" title="Run Now" (click)="runNow(job)" [disabled]="!job.canRunNow">Run Now</button>
                  <button type="button" title="Retry" (click)="retry(job)" [disabled]="!job.canRetry">Retry</button>
                  <button type="button" title="Disable" (click)="setEnabled(job, !job.isEnabled)">{{ job.isEnabled ? 'Disable' : 'Enable' }}</button>
                  <button type="button" title="View Logs" (click)="viewLogs(job)">Logs</button>
                  @if (resolutionLink(job); as link) {
                    <a [routerLink]="link.route" [queryParams]="link.queryParams" title="Resolve">Resolve</a>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="8">No jobs found.</td></tr>
            }
          </tbody>
        </table>
      </div>

      @if (selectedJob) {
        <section class="system-admin-subsection">
          <h5>{{ selectedJob }} Logs</h5>
          <div class="system-admin-table-wrap">
            <table class="system-admin-table">
              <thead>
                <tr>
                  <th>Started</th>
                  <th>Trigger</th>
                  <th>Status</th>
                  <th>Duration</th>
                  <th>Error</th>
                </tr>
              </thead>
              <tbody>
                @for (run of runs; track run.id) {
                  <tr>
                    <td>{{ run.startedOnUtc | date: 'short' }}</td>
                    <td>{{ run.triggerType }}</td>
                    <td><span class="status-pill" [class.warn]="isRunAttentionStatus(run)" [class.running]="run.status === 'Running'">{{ run.status }}</span></td>
                    <td>{{ formatDuration(run.durationMs) }}</td>
                    <td>{{ run.errorMessage || '-' }}</td>
                  </tr>
                } @empty {
                  <tr><td colspan="5">No runs found.</td></tr>
                }
              </tbody>
            </table>
          </div>
        </section>
      }
    </section>
  `,
})
export class BackgroundJobsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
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
  errorMessage = '';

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

  viewLogs(job: BackgroundJob) {
    this.selectedJob = job.jobName;
    this.api.listBackgroundJobRuns(job.jobName, { page: 1, pageSize: 10 }).subscribe({
      next: result => this.runs = result.items,
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  runNow(job: BackgroundJob) {
    this.api.runBackgroundJobNow(job.jobName, { reason: 'Manual admin run' }).subscribe({
      next: () => this.refreshSelected(job),
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  retry(job: BackgroundJob) {
    const lastFailed = this.selectedJob === job.jobName
      ? this.runs.find(run => run.status === 'Failed')
      : undefined;
    this.api.retryBackgroundJob(job.jobName, { failedRunId: lastFailed?.id, reason: 'Admin retry' }).subscribe({
      next: () => this.refreshSelected(job),
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  setEnabled(job: BackgroundJob, isEnabled: boolean) {
    const confirmed = window.confirm(`${isEnabled ? 'Enable' : 'Disable'} ${job.displayName || job.jobName}?`);
    if (!confirmed) return;

    this.api.setBackgroundJobEnabled(job.jobName, { isEnabled, reason: isEnabled ? 'Enabled by admin' : 'Disabled by admin' }).subscribe({
      next: updated => {
        this.jobs = this.jobs.map(item => item.jobName === updated.jobName ? updated : item);
      },
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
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
}
