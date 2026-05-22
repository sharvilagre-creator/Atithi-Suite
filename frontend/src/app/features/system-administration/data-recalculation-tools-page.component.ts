import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';

@Component({
  selector: 'app-data-recalculation-tools-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>Data Recalculation Tools</h4>
        <input type="text" [(ngModel)]="hotelId" placeholder="Hotel ID" />
        <input type="text" [(ngModel)]="entityId" placeholder="Entity ID" />
      </div>
      @if (message) { <p class="system-admin-success">{{ message }}</p> }
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <div class="system-admin-action-grid">
        <button type="button" (click)="run('recalculate-folio', 'GuestFolios')">Recalculate Folio</button>
        <button type="button" (click)="run('unlock-user', 'Users')">Unlock User</button>
        <button type="button" (click)="run('reset-user-password', 'Users')">Reset Password</button>
      </div>
    </section>
  `,
})
export class DataRecalculationToolsPageComponent {
  private readonly api = inject(ProductionReadinessService);
  hotelId = '';
  entityId = '';
  message = '';
  errorMessage = '';

  run(operationType: string, entityName: string) {
    const reason = window.prompt('Reason');
    if (!reason?.trim()) return;

    this.message = '';
    this.errorMessage = '';
    this.api.recordSupportOperation(operationType, {
      hotelId: this.hotelId || undefined,
      entityName,
      entityId: this.entityId || undefined,
      reason,
    }).subscribe({
      next: response => this.message = response.message || `${response.operationType} recorded.`,
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }
}
