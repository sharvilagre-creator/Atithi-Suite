import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { ApiErrorLog } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityPagerComponent, type AmenityPageEvent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-error-logs-page',
  standalone: true,
  imports: [CommonModule, FormsModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>{{ t('nav.error-logs', 'Error Logs') }}</h4>
        <input type="number" [(ngModel)]="statusCode" [placeholder]="t('common.status', 'Status')" (keyup.enter)="applyFilters()" />
        <input type="search" [(ngModel)]="path" [placeholder]="t('systemAdmin.placeholder.path', 'Path')" (keyup.enter)="applyFilters()" />
        <button type="button" (click)="applyFilters()">{{ t('systemAdmin.action.apply', 'Apply') }}</button>
      </div>
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <div class="system-admin-table-wrap">
        <table class="system-admin-table">
          <thead><tr><th>{{ t('systemAdmin.column.created', 'Created') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('common.code', 'Code') }}</th><th>{{ t('systemAdmin.column.method', 'Method') }}</th><th>{{ t('systemAdmin.column.path', 'Path') }}</th><th>{{ t('systemAdmin.column.elapsed', 'Elapsed') }}</th><th>{{ t('systemAdmin.column.message', 'Message') }}</th></tr></thead>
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
              <tr><td colspan="7">{{ t('systemAdmin.errorLogs.empty', 'No error logs found.') }}</td></tr>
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
export class ErrorLogsPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  private readonly translations = inject(TranslationService);
  items: ApiErrorLog[] = [];
  statusCode?: number;
  path = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.listErrorLogs({ statusCode: this.statusCode || undefined, path: this.path, page: this.page, pageSize: this.pageSize }).subscribe({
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

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
