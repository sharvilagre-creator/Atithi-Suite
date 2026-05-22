import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { AuditLog } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';

@Component({
  selector: 'app-audit-logs-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Audit Logs</h4>
        <input type="search" [(ngModel)]="search" placeholder="Search" (keyup.enter)="load()" />
        <button type="button" (click)="load()">Apply</button>
      </div>
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <div class="system-admin-table-wrap">
        <table class="system-admin-table">
          <thead><tr><th>Created</th><th>Hotel</th><th>Actor</th><th>Entity</th><th>Action</th><th>Trace</th></tr></thead>
          <tbody>
            @for (item of items; track item.id) {
              <tr>
                <td>{{ item.createdOnUtc | date: 'short' }}</td>
                <td>{{ item.hotelName || item.hotelId || '-' }}</td>
                <td>{{ item.actorName || item.userId || '-' }}</td>
                <td>{{ item.entityName }} {{ item.entityId || '' }}</td>
                <td>{{ item.actionType }}</td>
                <td>{{ item.traceId || '-' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="6">No audit logs found.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </section>
  `,
})
export class AuditLogsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  items: AuditLog[] = [];
  search = '';
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.listAuditLogs({ search: this.search, page: 1, pageSize: 25 }).subscribe({
      next: result => this.items = result.items,
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }
}
