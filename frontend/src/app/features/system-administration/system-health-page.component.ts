import { CommonModule } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import type { HealthCheckResponse } from '../../core/models/production-readiness.model';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { AmenityPagerComponent } from '../amenities-master/shared/amenity-pager.component';

@Component({
  selector: 'app-system-health-page',
  standalone: true,
  imports: [CommonModule, AmenityPagerComponent],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>System Health</h4>
        <button type="button" (click)="load()">Refresh</button>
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
            <thead><tr><th>Component</th><th>Status</th><th>Elapsed</th><th>Message</th></tr></thead>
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
}
