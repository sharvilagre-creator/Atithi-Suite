import { CommonModule } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  LocalizationAdminService,
  MasterTranslation,
  TranslationEntityKind,
} from '../../core/services/localization-admin.service';
import {
  SEO_DESCRIPTION_MAX_LENGTH,
  SEO_TITLE_MAX_LENGTH,
  validateSeoMetadata,
} from '../../core/seo/seo-validation';

interface EntityKindOption {
  kind: TranslationEntityKind;
  label: string;
  idLabel: string;
  primaryField: keyof MasterTranslation;
  descriptionField?: keyof MasterTranslation;
  termsField?: keyof MasterTranslation;
  seo: boolean;
}

const ENTITY_KINDS: EntityKindOption[] = [
  { kind: 'roomType', label: 'Room Type', idLabel: 'Room Type ID', primaryField: 'roomTypeName', descriptionField: 'description', seo: true },
  { kind: 'amenity', label: 'Amenity', idLabel: 'Amenity ID', primaryField: 'amenityName', descriptionField: 'description', seo: false },
  { kind: 'mealPlan', label: 'Meal Plan', idLabel: 'Meal Plan ID', primaryField: 'mealPlanName', descriptionField: 'description', seo: false },
  { kind: 'ratePlan', label: 'Rate Plan', idLabel: 'Rate Plan ID', primaryField: 'ratePlanName', descriptionField: 'description', termsField: 'termsText', seo: false },
  { kind: 'cancellationPolicy', label: 'Cancellation Policy', idLabel: 'Policy ID', primaryField: 'policyName', descriptionField: 'description', termsField: 'termsText', seo: false },
  { kind: 'chargeType', label: 'Charge Type', idLabel: 'Charge Type ID', primaryField: 'chargeTypeName', descriptionField: 'description', seo: false },
  { kind: 'hotelContent', label: 'Hotel Content', idLabel: 'Hotel ID', primaryField: 'displayName', descriptionField: 'shortDescription', termsField: 'termsAndConditions', seo: true },
];

@Component({
  selector: 'app-translation-management-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <main class="translation-management">
      <header class="page-header">
        <div>
          <p class="eyebrow">Localization</p>
          <h1>Translation Management</h1>
        </div>
        <div class="language-control">
          <label for="languageCode">Language</label>
          <select id="languageCode" [ngModel]="languageCode()" (ngModelChange)="languageCode.set($event)">
            <option value="en-IN">English India</option>
            <option value="mr-IN">Marathi India</option>
          </select>
        </div>
      </header>

      <section class="workspace">
        <div class="toolbar" role="tablist" aria-label="Translation entity type">
          <button
            *ngFor="let option of entityKinds"
            type="button"
            role="tab"
            [class.active]="option.kind === selectedKind()"
            (click)="selectKind(option.kind)"
          >
            {{ option.label }}
          </button>
        </div>

        <form class="translation-form" (ngSubmit)="saveMasterTranslation()">
          <div class="field-grid">
            <label>
              <span>{{ selectedOption().idLabel }}</span>
              <input name="entityId" required [ngModel]="entityId()" (ngModelChange)="entityId.set($event)" />
            </label>
            <label>
              <span>{{ selectedOption().label }} Name</span>
              <input name="primaryValue" required [ngModel]="primaryValue()" (ngModelChange)="primaryValue.set($event)" />
            </label>
            <label class="wide" *ngIf="selectedOption().descriptionField">
              <span>Description</span>
              <textarea name="description" rows="3" [ngModel]="description()" (ngModelChange)="description.set($event)"></textarea>
            </label>
            <label class="wide" *ngIf="selectedOption().termsField">
              <span>Terms</span>
              <textarea name="terms" rows="3" [ngModel]="terms()" (ngModelChange)="terms.set($event)"></textarea>
            </label>
            <label *ngIf="selectedOption().seo">
              <span>SEO Title</span>
              <input name="seoTitle" [attr.maxlength]="seoTitleMaxLength" [ngModel]="seoTitle()" (ngModelChange)="seoTitle.set($event)" />
              <small class="field-hint">{{ seoTitle().length }} / {{ seoTitleMaxLength }}</small>
              <small class="field-error" *ngIf="seoValidation().errors.seoTitle">{{ seoValidation().errors.seoTitle }}</small>
            </label>
            <label *ngIf="selectedOption().seo">
              <span>SEO Description</span>
              <input name="seoDescription" [attr.maxlength]="seoDescriptionMaxLength" [ngModel]="seoDescription()" (ngModelChange)="seoDescription.set($event)" />
              <small class="field-hint">{{ seoDescription().length }} / {{ seoDescriptionMaxLength }}</small>
              <small class="field-error" *ngIf="seoValidation().errors.seoDescription">{{ seoValidation().errors.seoDescription }}</small>
            </label>
          </div>

          <div class="actions">
            <button type="button" class="secondary" (click)="loadMasterTranslation()" [disabled]="!entityId().trim()">Load</button>
            <button type="submit" [disabled]="!canSaveMaster()">Save</button>
          </div>
        </form>

        <form class="translation-form generic" (ngSubmit)="saveGenericTranslation()">
          <h2>Generic Entity Translation</h2>
          <div class="field-grid">
            <label>
              <span>Entity Type</span>
              <input name="genericEntityType" required [ngModel]="genericEntityType()" (ngModelChange)="genericEntityType.set($event)" />
            </label>
            <label>
              <span>Entity ID</span>
              <input name="genericEntityId" required [ngModel]="genericEntityId()" (ngModelChange)="genericEntityId.set($event)" />
            </label>
            <label>
              <span>Field Name</span>
              <input name="genericFieldName" required [ngModel]="genericFieldName()" (ngModelChange)="genericFieldName.set($event)" />
            </label>
            <label>
              <span>Translated Value</span>
              <input name="genericValue" required [ngModel]="genericValue()" (ngModelChange)="genericValue.set($event)" />
            </label>
          </div>
          <div class="actions">
            <button type="button" class="secondary" (click)="loadGenericTranslation()" [disabled]="!canLoadGeneric()">Load</button>
            <button type="submit" [disabled]="!canSaveGeneric()">Save</button>
          </div>
        </form>

        <p class="status" *ngIf="statusMessage()">{{ statusMessage() }}</p>
      </section>
    </main>
  `,
  styles: [`
    .translation-management { padding: 24px; color: #172033; }
    .page-header { display: flex; align-items: end; justify-content: space-between; gap: 16px; margin-bottom: 20px; }
    .eyebrow { margin: 0 0 4px; color: #5d667a; font-size: 12px; font-weight: 700; text-transform: uppercase; letter-spacing: 0; }
    h1 { margin: 0; font-size: 28px; line-height: 1.2; }
    h2 { margin: 0 0 12px; font-size: 18px; }
    .language-control, label { display: grid; gap: 6px; font-size: 13px; font-weight: 650; color: #3d4658; }
    .field-hint { color: #667085; font-size: 12px; font-weight: 600; }
    .field-error { color: #b42318; font-size: 12px; font-weight: 700; }
    select, input, textarea { width: 100%; border: 1px solid #cbd2df; border-radius: 6px; padding: 10px 12px; font: inherit; color: #172033; background: #fff; }
    textarea { resize: vertical; }
    .workspace { display: grid; gap: 18px; max-width: 1120px; }
    .toolbar { display: flex; flex-wrap: wrap; gap: 8px; }
    .toolbar button, .actions button { border: 1px solid #b8c1d3; border-radius: 6px; padding: 9px 12px; background: #fff; color: #172033; font-weight: 700; cursor: pointer; }
    .toolbar button.active, .actions button:not(.secondary) { border-color: #0f766e; background: #0f766e; color: #fff; }
    .actions button:disabled { cursor: not-allowed; opacity: .55; }
    .translation-form { display: grid; gap: 14px; padding: 16px 0; border-top: 1px solid #e3e7ef; }
    .field-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px; }
    .wide { grid-column: 1 / -1; }
    .actions { display: flex; gap: 10px; justify-content: flex-end; }
    .status { margin: 0; color: #0f766e; font-weight: 700; }
    @media (max-width: 720px) {
      .translation-management { padding: 16px; }
      .page-header { align-items: stretch; flex-direction: column; }
      .field-grid { grid-template-columns: 1fr; }
      .actions { justify-content: stretch; }
      .actions button { flex: 1; }
    }
  `],
})
export class TranslationManagementPageComponent {
  private readonly service = inject(LocalizationAdminService);

  readonly seoTitleMaxLength = SEO_TITLE_MAX_LENGTH;
  readonly seoDescriptionMaxLength = SEO_DESCRIPTION_MAX_LENGTH;
  readonly entityKinds = ENTITY_KINDS;
  readonly selectedKind = signal<TranslationEntityKind>('roomType');
  readonly selectedOption = computed(() => ENTITY_KINDS.find(option => option.kind === this.selectedKind()) ?? ENTITY_KINDS[0]);
  readonly languageCode = signal('mr-IN');
  readonly entityId = signal('');
  readonly primaryValue = signal('');
  readonly description = signal('');
  readonly terms = signal('');
  readonly seoTitle = signal('');
  readonly seoDescription = signal('');
  readonly genericEntityType = signal('PaymentMethods');
  readonly genericEntityId = signal('');
  readonly genericFieldName = signal('PaymentMethodName');
  readonly genericValue = signal('');
  readonly statusMessage = signal('');
  readonly seoValidation = computed(() => this.selectedOption().seo
    ? validateSeoMetadata({ seoTitle: this.seoTitle(), seoDescription: this.seoDescription() })
    : { valid: true, errors: {} });

  selectKind(kind: TranslationEntityKind) {
    this.selectedKind.set(kind);
    this.clearMasterFields(false);
  }

  loadMasterTranslation() {
    const id = this.entityId().trim();
    if (!id) return;

    this.service.getMasterTranslation(this.selectedKind(), id, this.languageCode()).subscribe({
      next: translation => {
        this.applyMasterTranslation(translation);
        this.statusMessage.set('Translation loaded.');
      },
    });
  }

  saveMasterTranslation() {
    if (!this.canSaveMaster()) {
      this.statusMessage.set('Fix SEO metadata before saving.');
      return;
    }

    this.service.saveMasterTranslation(this.selectedKind(), this.entityId().trim(), this.buildMasterPayload()).subscribe({
      next: translation => {
        this.applyMasterTranslation(translation);
        this.statusMessage.set('Translation saved.');
      },
    });
  }

  loadGenericTranslation() {
    if (!this.canLoadGeneric()) return;

    this.service.getEntityTranslation({
      entityType: this.genericEntityType(),
      entityId: this.genericEntityId(),
      fieldName: this.genericFieldName(),
      languageCode: this.languageCode(),
    }).subscribe({
      next: translation => {
        this.genericValue.set(translation.translatedValue);
        this.statusMessage.set('Translation loaded.');
      },
    });
  }

  saveGenericTranslation() {
    if (!this.canSaveGeneric()) return;

    this.service.saveEntityTranslations([{
      entityType: this.genericEntityType(),
      entityId: this.genericEntityId(),
      fieldName: this.genericFieldName(),
      languageCode: this.languageCode(),
      translatedValue: this.genericValue(),
    }]).subscribe({
      next: translations => {
        this.genericValue.set(translations[0]?.translatedValue ?? this.genericValue());
        this.statusMessage.set('Translation saved.');
      },
    });
  }

  canSaveMaster() {
    return Boolean(this.entityId().trim() && this.primaryValue().trim() && this.seoValidation().valid);
  }

  canLoadGeneric() {
    return Boolean(this.genericEntityType().trim() && this.genericEntityId().trim() && this.genericFieldName().trim());
  }

  canSaveGeneric() {
    return this.canLoadGeneric() && Boolean(this.genericValue().trim());
  }

  private buildMasterPayload(): MasterTranslation {
    const option = this.selectedOption();
    const payload: MasterTranslation = { languageCode: this.languageCode() };
    setPayloadField(payload, option.primaryField, this.primaryValue().trim());
    if (option.descriptionField) setPayloadField(payload, option.descriptionField, this.description().trim());
    if (option.termsField) setPayloadField(payload, option.termsField, this.terms().trim());
    if (option.seo) {
      payload.seoTitle = this.seoTitle().trim();
      payload.seoDescription = this.seoDescription().trim();
    }
    return payload;
  }

  private applyMasterTranslation(translation: MasterTranslation) {
    const option = this.selectedOption();
    this.primaryValue.set(String(translation[option.primaryField] ?? ''));
    this.description.set(String(option.descriptionField ? translation[option.descriptionField] ?? '' : ''));
    this.terms.set(String(option.termsField ? translation[option.termsField] ?? '' : ''));
    this.seoTitle.set(translation.seoTitle ?? '');
    this.seoDescription.set(translation.seoDescription ?? '');
  }

  private clearMasterFields(clearId = true) {
    if (clearId) this.entityId.set('');
    this.primaryValue.set('');
    this.description.set('');
    this.terms.set('');
    this.seoTitle.set('');
    this.seoDescription.set('');
    this.statusMessage.set('');
  }
}

function setPayloadField(payload: MasterTranslation, field: keyof MasterTranslation, value: string) {
  (payload as unknown as Record<string, unknown>)[field] = value;
}
