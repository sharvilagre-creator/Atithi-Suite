import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { AuditLog } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-audit-logs-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Audit Logs</h4>
        <input type="search" [(ngModel)]="search" placeholder="Search" (keyup.enter)="applyFilters()" />
        <button type="button" (click)="applyFilters()">Apply</button>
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
        <app-amenity-pager
          [length]="totalCount"
          [pageIndex]="page - 1"
          [pageSize]="pageSize"
          [pageSizeOptions]="[20, 50, 100]"
          [enableExport]="false"
          (page)="changePage($event)"
        />
      </div>
    </section>
  `,
})
export class AuditLogsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  items: AuditLog[] = [];
  search = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.listAuditLogs({ search: this.search, page: this.page, pageSize: this.pageSize }).subscribe({
      next: result => {
        this.items = result.items;
        this.totalCount = result.totalCount;
      },
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  applyFilters() {
    this.page = 1;
    this.load();
  }

  changePage(event: AmenityPageEvent) {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.load();
  }
}
