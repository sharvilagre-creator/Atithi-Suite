import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { FailedNotification } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-failed-notifications-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Failed Notifications</h4>
        <input type="search" [(ngModel)]="recipient" placeholder="Recipient" (keyup.enter)="applyFilters()" />
        <button type="button" (click)="applyFilters()">Apply</button>
      </div>
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <table class="system-admin-table">
        <thead><tr><th>Scheduled</th><th>Event</th><th>Channel</th><th>Recipient</th><th>Attempts</th><th>Error</th><th>Actions</th></tr></thead>
        <tbody>
          @for (item of items; track item.id) {
            <tr>
              <td>{{ item.scheduledOnUtc | date: 'short' }}</td>
              <td>{{ item.eventCode }}</td>
              <td>{{ item.channel }}</td>
              <td>{{ item.recipientAddress }}</td>
              <td>{{ item.attemptCount }} / {{ item.maxAttempts }}</td>
              <td>{{ item.lastError || '-' }}</td>
              <td><button type="button" (click)="retry(item)">Retry</button></td>
            </tr>
          } @empty {
            <tr><td colspan="7">No failed notifications found.</td></tr>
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
    </section>
  `,
})
export class FailedNotificationsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  items: FailedNotification[] = [];
  recipient = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.listFailedNotifications({ recipient: this.recipient, page: this.page, pageSize: this.pageSize }).subscribe({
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

  retry(item: FailedNotification) {
    const reason = window.prompt('Retry reason');
    if (!reason?.trim()) return;
    this.api.retryFailedNotification(item.id, { reason }).subscribe({
      next: () => this.load(),
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }
}
