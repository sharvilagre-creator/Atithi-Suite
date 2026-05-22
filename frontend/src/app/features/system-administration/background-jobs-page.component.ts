import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { BackgroundJob, BackgroundJobRun } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';

@Component({
  selector: 'app-background-jobs-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Background Jobs</h4>
        <button type="button" class="btn btn-sm btn-outline-primary" (click)="load()">Refresh</button>
      </div>

      @if (errorMessage) {
        <p class="system-admin-error" role="alert">{{ errorMessage }}</p>
      }

      <div class="system-admin-table-wrap">
        <table class="system-admin-table">
          <thead>
            <tr>
              <th>Job Name</th>
              <th>Last Run</th>
              <th>Next Run</th>
              <th>Status</th>
              <th>Duration</th>
              <th>Error Message</th>
              <th>Actions</th>
            </tr>
          </thead>
          <tbody>
            @for (job of jobs; track job.jobName) {
              <tr>
                <td>{{ job.displayName || job.jobName }}</td>
                <td>{{ job.lastRunOnUtc ? (job.lastRunOnUtc | date: 'short') : '-' }}</td>
                <td>{{ job.nextRunOnUtc ? (job.nextRunOnUtc | date: 'short') : '-' }}</td>
                <td><span class="status-pill" [class.off]="!job.isEnabled">{{ job.status }}</span></td>
                <td>{{ job.durationMs ?? '-' }}</td>
                <td>{{ job.errorMessage || '-' }}</td>
                <td class="system-admin-actions">
                  <button type="button" title="Run Now" (click)="runNow(job)" [disabled]="!job.canRunNow">Run Now</button>
                  <button type="button" title="Retry" (click)="retry(job)" [disabled]="!job.canRetry">Retry</button>
                  <button type="button" title="Disable" (click)="setEnabled(job, !job.isEnabled)">{{ job.isEnabled ? 'Disable' : 'Enable' }}</button>
                  <button type="button" title="View Logs" (click)="viewLogs(job)">Logs</button>
                </td>
              </tr>
            } @empty {
              <tr><td colspan="7">No jobs found.</td></tr>
            }
          </tbody>
        </table>
      </div>

      @if (selectedJob) {
        <section class="system-admin-subsection">
          <h5>{{ selectedJob }} Logs</h5>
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
                  <td>{{ run.status }}</td>
                  <td>{{ run.durationMs ?? '-' }}</td>
                  <td>{{ run.errorMessage || '-' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="5">No runs found.</td></tr>
              }
            </tbody>
          </table>
        </section>
      }
    </section>
  `,
})
export class BackgroundJobsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);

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
        if (!this.selectedJob && jobs.length > 0) {
          this.viewLogs(jobs[0]);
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
    const lastFailed = this.runs.find(run => run.status === 'Failed');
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

  private refreshSelected(job: BackgroundJob) {
    this.load();
    this.viewLogs(job);
  }
}
