import { CommonModule } from '@angular/common';
import { Component, EventEmitter, Input, Output, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import type { RoomMaster, RoomStatusChangeRequest, RoomStatusChangeResult } from '../../../core/models/room-setup.model';
import { RoomStatusService } from '../../../core/services/room-status.service';
import { TranslationService } from '../../../core/services/translation.service';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import { roomSetupErrorMessage } from '../room-setup-form-errors';
import { AmenityToastComponent, type AmenityToastType } from '../../amenities-master/shared/amenity-toast.component';

const OCCUPANCY_STATUSES = ['Vacant', 'Occupied', 'Reserved', 'DueIn', 'DueOut', 'CheckedOut'];
const HOUSEKEEPING_STATUSES = ['Clean', 'Dirty', 'InCleaning', 'Inspected', 'Blocked'];
const MAINTENANCE_STATUSES = ['None', 'UnderMaintenance', 'OutOfService', 'OutOfOrder'];
const OPERATIONAL_STATUSES = ['Active', 'Inactive'];

interface RoomStatusDialogDraft {
  occupancyStatus: string;
  housekeepingStatus: string;
  maintenanceStatus: string;
  operationalStatus: string;
  availableForBooking: '' | 'true' | 'false';
  effectiveFrom: string;
  effectiveTo: string;
  reason: string;
  allowDirtyOverride: boolean;
}

@Component({
  selector: 'app-room-status-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule, TranslatePipe, AmenityToastComponent],
  styleUrl: './room-status-update.component.css',
  template: `
    <section class="amenity-modal-backdrop" role="presentation" (click)="close.emit()">
      <section class="amenity-modal room-modal" role="dialog" aria-modal="true" (click)="$event.stopPropagation()">
        @if (toast; as currentToast) {
          <app-amenity-toast [message]="currentToast.message" [type]="currentToast.type" (close)="toast = null" />
        }
        <h2 class="amenity-modal-title">{{ 'roomStatusUpdate.updateSelected' | t }}</h2>
        <form class="amenity-dialog-form" (ngSubmit)="save()">
          <section class="amenity-modal-body">
            <section class="room-dialog-grid">
              <label class="amenity-field">
                <span>{{ 'roomMaster.occupancyStatus' | t }}</span>
                <select class="amenity-select" name="occupancyStatus" [(ngModel)]="draft.occupancyStatus">
                  <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
                  @for (status of occupancyStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('occupancy', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.housekeepingStatus' | t }}</span>
                <select class="amenity-select" name="housekeepingStatus" [(ngModel)]="draft.housekeepingStatus">
                  <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
                  @for (status of housekeepingStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('housekeeping', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.maintenanceStatus' | t }}</span>
                <select class="amenity-select" name="maintenanceStatus" [(ngModel)]="draft.maintenanceStatus">
                  <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
                  @for (status of maintenanceStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('maintenance', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.operationalStatus' | t }}</span>
                <select class="amenity-select" name="operationalStatus" [(ngModel)]="draft.operationalStatus">
                  <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
                  @for (status of operationalStatuses; track status) {
                    <option [value]="status">{{ statusTranslationKey('operational', status) | t }}</option>
                  }
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomMaster.availableForBooking' | t }}</span>
                <select class="amenity-select" name="availableForBooking" [(ngModel)]="draft.availableForBooking">
                  <option value="">{{ 'roomStatusUpdate.noChange' | t }}</option>
                  <option value="true">{{ 'common.yes' | t }}</option>
                  <option value="false">{{ 'common.no' | t }}</option>
                </select>
              </label>
              <label class="amenity-field">
                <span>{{ 'roomStatusUpdate.effectiveFrom' | t }}</span>
                <input class="amenity-input" type="date" name="effectiveFrom" [(ngModel)]="draft.effectiveFrom" />
              </label>
              <label class="amenity-field">
                <span>{{ 'roomStatusUpdate.effectiveTo' | t }}</span>
                <input class="amenity-input" type="date" name="effectiveTo" [(ngModel)]="draft.effectiveTo" />
              </label>
              <label class="status-checkbox">
                <input type="checkbox" name="allowDirtyOverride" [(ngModel)]="draft.allowDirtyOverride" />
                {{ 'roomStatusUpdate.overrideAllowed' | t }}
              </label>
              <label class="amenity-field span-3">
                <span>{{ 'roomStatusUpdate.reason' | t }}</span>
                <textarea class="amenity-input" rows="3" name="reason" maxlength="500" [(ngModel)]="draft.reason"></textarea>
              </label>
            </section>
          </section>
          <footer class="amenity-modal-actions">
            <button class="amenity-cancel-button" type="button" [disabled]="saving" (click)="close.emit()">{{ 'common.cancel' | t }}</button>
            <button class="amenity-primary-button" type="submit" [disabled]="saving">{{ 'roomStatusUpdate.applyStatus' | t }}</button>
          </footer>
        </form>
      </section>
    </section>
  `,
})
export class RoomStatusDialogComponent {
  private readonly roomStatus = inject(RoomStatusService);
  private readonly translations = inject(TranslationService);

  @Input({ required: true }) room!: RoomMaster;
  @Output() saved = new EventEmitter<RoomStatusChangeResult>();
  @Output() close = new EventEmitter<void>();

  readonly occupancyStatuses = OCCUPANCY_STATUSES;
  readonly housekeepingStatuses = HOUSEKEEPING_STATUSES;
  readonly maintenanceStatuses = MAINTENANCE_STATUSES;
  readonly operationalStatuses = OPERATIONAL_STATUSES;
  draft: RoomStatusDialogDraft = this.emptyDraft();
  saving = false;
  toast: { message: string; type: AmenityToastType } | null = null;

  validateDraft() {
    if (!this.hasChange()) {
      return this.t('roomStatusUpdate.validation.chooseStatus', 'Choose at least one status to update.');
    }

    if (this.draft.effectiveFrom && this.draft.effectiveTo && this.draft.effectiveTo < this.draft.effectiveFrom) {
      return this.t('roomStatusUpdate.validation.effectiveTo', 'Effective to must be on or after effective from.');
    }

    return null;
  }

  save() {
    const validation = this.validateDraft();
    if (validation) {
      this.toast = { message: validation, type: 'error' };
      return;
    }

    this.saving = true;
    this.roomStatus.updateRoomStatus(this.room.roomId, this.toRequest()).subscribe({
      next: result => {
        this.saving = false;
        this.saved.emit(result);
      },
      error: error => {
        this.saving = false;
        this.toast = {
          message: roomSetupErrorMessage(error, this.t('roomStatusUpdate.updateFailed', 'Room status update failed.')),
          type: 'error',
        };
      },
    });
  }

  statusTranslationKey(group: string, status: string) {
    return `roomStatus.${group}.${status}`;
  }

  private toRequest(): RoomStatusChangeRequest {
    return {
      occupancyStatus: this.draft.occupancyStatus || null,
      housekeepingStatus: this.draft.housekeepingStatus || null,
      maintenanceStatus: this.draft.maintenanceStatus || null,
      operationalStatus: this.draft.operationalStatus || null,
      isAvailableForBooking: this.draft.availableForBooking === '' ? null : this.draft.availableForBooking === 'true',
      effectiveFrom: this.draft.effectiveFrom || null,
      effectiveTo: this.draft.effectiveTo || null,
      reason: this.draft.reason.trim() || null,
      allowDirtyOverride: this.draft.allowDirtyOverride,
    };
  }

  private hasChange() {
    return Boolean(
      this.draft.occupancyStatus ||
      this.draft.housekeepingStatus ||
      this.draft.maintenanceStatus ||
      this.draft.operationalStatus ||
      this.draft.availableForBooking
    );
  }

  private emptyDraft(): RoomStatusDialogDraft {
    return {
      occupancyStatus: '',
      housekeepingStatus: '',
      maintenanceStatus: '',
      operationalStatus: '',
      availableForBooking: '',
      effectiveFrom: '',
      effectiveTo: '',
      reason: '',
      allowDirtyOverride: false,
    };
  }

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
