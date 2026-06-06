import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type {
  RoomImportCommitResult,
  RoomImportRowResult,
  RoomImportValidationResult,
} from '../../../core/models/room-setup.model';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';
import { roomSetupErrorMessage } from '../room-setup-form-errors';

@Component({
  selector: 'app-room-import',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityToastComponent],
  styleUrl: './bulk-room-creation.component.css',
  template: `
    <section class="amenity-panel bulk-room-panel">
      @if (toast(); as currentToast) {
        <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="dismissToast()" />
      }

      <section class="bulk-room-layout">
        <form class="bulk-room-form" (ngSubmit)="validateImport()">
          <header class="bulk-command-bar">
            <section class="bulk-command-summary">
              <strong>{{ summaryText() }}</strong>
              <span>{{ secondarySummaryText() }}</span>
            </section>
            <button class="amenity-primary-button" type="submit" [disabled]="validating() || committing()">
              {{ validating() ? ('common.loading' | t) : ('roomImport.validate' | t) }}
            </button>
          </header>

          <section class="bulk-section">
            <h4>{{ 'roomImport.file' | t }}</h4>
            <section class="bulk-grid">
              <label class="amenity-field">
                <span>{{ 'roomImport.fileName' | t }}</span>
                <input class="amenity-input" name="fileName" maxlength="120" [(ngModel)]="fileName" />
              </label>
              <section class="bulk-actions span-2">
                <button class="amenity-secondary-button" type="button" (click)="loadTemplate()" [disabled]="loadingTemplate()">
                  {{ loadingTemplate() ? ('common.loading' | t) : ('roomImport.template' | t) }}
                </button>
                <button class="amenity-primary-button" type="button" (click)="commitImport()" [disabled]="!validationResult() || committing()">
                  {{ committing() ? ('common.loading' | t) : ('roomImport.commit' | t) }}
                </button>
              </section>
              <label class="amenity-field span-2">
                <span>{{ 'roomImport.csvContent' | t }} <b>*</b></span>
                <textarea class="amenity-input" rows="16" name="content" required [(ngModel)]="content"></textarea>
              </label>
            </section>
          </section>
        </form>

        <section class="bulk-preview">
          <header class="bulk-preview-header">
            <h4>{{ 'roomImport.results' | t }}</h4>
            @if (failedCount() > 0) {
              <span class="bulk-warning">{{ failedCount() }} {{ 'roomImport.failed' | t }}</span>
            }
          </header>
          <section class="amenity-table-wrap">
            <section class="amenity-table-scroll bulk-preview-scroll" tabindex="0" [attr.aria-label]="'roomImport.resultTable' | t">
              <table class="amenity-grid bulk-preview-grid">
                <thead>
                  <tr>
                    <th>{{ 'roomImport.row' | t }}</th>
                    <th>{{ 'roomMaster.roomNumber' | t }}</th>
                    <th>{{ 'common.status' | t }}</th>
                    <th>{{ 'roomImport.message' | t }}</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of resultRows(); track row.rowNumber) {
                    <tr [class.preview-existing]="row.status !== 'Valid' && row.status !== 'Created'">
                      <td>{{ row.rowNumber }}</td>
                      <td><strong>{{ row.roomNumber || '-' }}</strong></td>
                      <td>
                        <span class="bulk-status" [class.existing]="row.status !== 'Valid' && row.status !== 'Created'">
                          {{ row.status }}
                        </span>
                      </td>
                      <td>{{ row.message || '-' }}</td>
                    </tr>
                  }
                </tbody>
              </table>
            </section>
          </section>
        </section>
      </section>
    </section>
  `,
})
export class RoomImportComponent {
  private readonly roomApi = inject(RoomApiService);
  private readonly translations = inject(TranslationService);

  readonly loadingTemplate = signal(false);
  readonly validating = signal(false);
  readonly committing = signal(false);
  readonly validationResult = signal<RoomImportValidationResult | null>(null);
  readonly commitResult = signal<RoomImportCommitResult | null>(null);
  readonly toast = signal<{ message: string; type: AmenityToastType } | null>(null);
  private toastTimer: ReturnType<typeof setTimeout> | null = null;

  fileName = 'rooms.csv';
  content = '';

  readonly resultRows = computed<RoomImportRowResult[]>(() =>
    this.commitResult()?.rows ?? this.validationResult()?.rows ?? []
  );
  readonly failedCount = computed(() => {
    const result = this.commitResult();
    if (result) return result.failedCount;
    return this.validationResult()?.failedCount ?? 0;
  });
  readonly summaryText = computed(() => {
    const commit = this.commitResult();
    if (commit) {
      return this.t('roomImport.commitSummary', '{created} created', { created: commit.createdCount });
    }

    const validation = this.validationResult();
    if (validation) {
      return this.t('roomImport.validationSummary', '{valid} valid', { valid: validation.successCount });
    }

    return this.t('roomImport.ready', 'Ready to validate');
  });
  readonly secondarySummaryText = computed(() => {
    const commit = this.commitResult();
    if (commit) {
      return this.t('roomImport.commitFailedSummary', '{failed} failed', { failed: commit.failedCount });
    }

    const validation = this.validationResult();
    if (validation) {
      return this.t('roomImport.validationFailedSummary', '{failed} failed', { failed: validation.failedCount });
    }

    return this.t('roomImport.awaitingCsv', 'Paste CSV content to begin.');
  });

  loadTemplate() {
    this.loadingTemplate.set(true);
    this.roomApi.getRoomImportTemplate().subscribe({
      next: template => {
        this.loadingTemplate.set(false);
        this.content = template;
        this.showToast(this.t('roomImport.templateLoaded', 'Template loaded.'));
      },
      error: () => {
        this.loadingTemplate.set(false);
        this.showToast(this.t('roomImport.templateFailed', 'Template could not be loaded.'), 'error', 4200);
      },
    });
  }

  validateImport() {
    if (!this.content.trim()) {
      this.showToast(this.t('roomImport.validation.contentRequired', 'CSV content is required.'), 'error', 4200);
      return;
    }

    this.validating.set(true);
    this.commitResult.set(null);
    this.roomApi.validateRoomImport({ fileName: this.fileName.trim() || null, content: this.content }).subscribe({
      next: result => {
        this.validating.set(false);
        this.validationResult.set(result);
        this.showToast(this.t('roomImport.validationComplete', 'Import validation completed.'));
      },
      error: error => {
        this.validating.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomImport.validationFailed', 'Import validation failed.')), 'error', 4200);
      },
    });
  }

  commitImport() {
    const batchId = this.validationResult()?.batchId;
    if (!batchId) {
      this.showToast(this.t('roomImport.validationRequired', 'Validate the import before commit.'), 'error', 4200);
      return;
    }

    this.committing.set(true);
    this.roomApi.commitRoomImport(batchId).subscribe({
      next: result => {
        this.committing.set(false);
        this.commitResult.set(result);
        this.showToast(this.t('roomImport.commitComplete', 'Import committed.'));
      },
      error: error => {
        this.committing.set(false);
        this.showToast(roomSetupErrorMessage(error, this.t('roomImport.commitFailed', 'Import commit failed.')), 'error', 4200);
      },
    });
  }

  dismissToast() {
    this.toast.set(null);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = null;
  }

  private showToast(message: string, type: AmenityToastType = 'success', duration = 2600) {
    this.toast.set({ message, type });
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), duration);
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
