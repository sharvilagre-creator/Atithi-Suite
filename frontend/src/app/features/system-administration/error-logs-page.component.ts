import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { ApiErrorLog } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';

@Component({
  selector: 'app-error-logs-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Error Logs</h4>
        <input type="number" [(ngModel)]="statusCode" placeholder="Status" (keyup.enter)="load()" />
        <input type="search" [(ngModel)]="path" placeholder="Path" (keyup.enter)="load()" />
        <button type="button" (click)="load()">Apply</button>
      </div>
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <div class="system-admin-table-wrap">
        <table class="system-admin-table">
          <thead><tr><th>Created</th><th>Status</th><th>Code</th><th>Method</th><th>Path</th><th>Elapsed</th><th>Message</th></tr></thead>
          <tbody>
            @for (item of items; track item.id) {
              <tr>
                <td>{{ item.createdOnUtc | date: 'short' }}</td>
                <td>{{ item.statusCode }}</td>
                <td>{{ item.errorCode || '-' }}</td>
                <td>{{ item.httpMethod }}</td>
                <td>{{ item.requestPath }}</td>
                <td>{{ item.elapsedMs }}</td>
                <td>{{ item.errorMessage }}</td>
              </tr>
            } @empty {
              <tr><td colspan="7">No error logs found.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class ErrorLogsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  items: ApiErrorLog[] = [];
  statusCode?: number;
  path = '';
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.listErrorLogs({ statusCode: this.statusCode || undefined, path: this.path, page: 1, pageSize: 25 }).subscribe({
      next: result => this.items = result.items,
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }
}
