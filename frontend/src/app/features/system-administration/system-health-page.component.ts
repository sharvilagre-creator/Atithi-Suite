import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import type { HealthCheckResponse } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';
import { AmenityPagerComponent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-system-health-page',
  standalone: true,
  imports: [CommonModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>{{ t('nav.system-health', 'System Health') }}</h4>
        <button type="button" (click)="load()">{{ t('common.refresh', 'Refresh') }}</button>
      </div>
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      @if (health) {
        <section class="system-health-summary">
          <strong>{{ health.status }}</strong>
          <span>{{ health.checkedOnUtc | date: 'medium' }}</span>
          <span>{{ health.traceId || '-' }}</span>
        </section>
        <div class="system-admin-table-wrap">
          <table class="system-admin-table">
            <thead><tr><th>{{ t('systemAdmin.column.component', 'Component') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('systemAdmin.column.elapsed', 'Elapsed') }}</th><th>{{ t('systemAdmin.column.message', 'Message') }}</th></tr></thead>
            <tbody>
              @for (component of health.components; track component.name) {
                <tr>
                  <td>{{ component.name }}</td>
                  <td>{{ component.status }}</td>
                  <td>{{ component.elapsedMs ?? '-' }}</td>
                  <td>{{ component.message || '-' }}</td>
                </tr>
              }
            </tbody>
          </table>
          <app-amenity-pager
            [length]="health.components.length"
            [pageSize]="20"
            [pageSizeOptions]="[20, 50, 100]"
            [enableDomPagination]="true"
            [enableExport]="false"
          />
        </div>
      }
    </section>
  `,
})
export class SystemHealthPageComponent implements OnInit {
  private readonly api = inject(ProductionReadinessService);
  private readonly translations = inject(TranslationService);
  health?: HealthCheckResponse;
  errorMessage = '';

  ngOnInit() {
    this.load();
  }

  load() {
    this.errorMessage = '';
    this.api.getSystemHealth().subscribe({
      next: response => this.health = response,
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
