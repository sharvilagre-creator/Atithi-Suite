import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ProductionReadinessService } from '../../core/services/production-readiness.service';
import { TranslationService } from '../../core/services/translation.service';

@Component({
  selector: 'app-data-recalculation-tools-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <section class="system-admin-page">
      <div class="system-admin-toolbar">
        <h4>{{ t('nav.data-recalculation-tools', 'Data Recalculation Tools') }}</h4>
        <input type="text" [(ngModel)]="hotelId" [placeholder]="t('systemAdmin.placeholder.hotelId', 'Hotel ID')" />
        <input type="text" [(ngModel)]="entityId" [placeholder]="t('systemAdmin.placeholder.entityId', 'Entity ID')" />
      </div>
      @if (message) { <p class="system-admin-success">{{ message }}</p> }
      @if (errorMessage) { <p class="system-admin-error" role="alert">{{ errorMessage }}</p> }
      <div class="system-admin-action-grid">
        <button type="button" (click)="run('recalculate-folio', 'GuestFolios')">{{ t('systemAdmin.action.recalculateFolio', 'Recalculate Folio') }}</button>
        <button type="button" (click)="run('unlock-user', 'Users')">{{ t('systemAdmin.action.unlockUser', 'Unlock User') }}</button>
        <button type="button" (click)="run('reset-user-password', 'Users')">{{ t('systemAdmin.action.resetPassword', 'Reset Password') }}</button>
      </div>
    </section>
  `,
})
export class DataRecalculationToolsPageComponent {
  private readonly api = inject(ProductionReadinessService);
  private readonly translations = inject(TranslationService);
  hotelId = '';
  entityId = '';
  message = '';
  errorMessage = '';

  run(operationType: string, entityName: string) {
    const reason = window.prompt(this.t('systemAdmin.prompt.reason', 'Reason'));
    if (!reason?.trim()) return;

    this.message = '';
    this.errorMessage = '';
    this.api.recordSupportOperation(operationType, {
      hotelId: this.hotelId || undefined,
      entityName,
      entityId: this.entityId || undefined,
      reason,
    }).subscribe({
      next: response => this.message = response.message || this.t('systemAdmin.operationRecorded', '{operation} recorded.', { operation: response.operationType }),
      error: error => this.errorMessage = this.api.standardErrorMessage(error),
    });
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
