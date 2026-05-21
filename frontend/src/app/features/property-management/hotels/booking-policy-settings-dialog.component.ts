import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';
import type { HotelPropertyListItem, HotelPropertyLookup } from '../../../core/models/hotel-property.model';
import {
  HOTEL_BOOKING_POLICY_STATUS_OPTIONS,
  ID_PROOF_REQUIRED_AT_OPTIONS,
  createDefaultBookingPolicySettingsRequest,
  type HotelBookingPolicySettingsRequest,
  type HotelBookingPolicySettingsRow,
  type HotelBookingPolicySettingsStatus,
  type IdProofRequiredAt,
} from '../../../core/models/hotel-booking-policy-settings.model';

@Component({
  selector: 'app-booking-policy-settings-dialog',
  standalone: true,
  imports: [ReactiveFormsModule, TranslatePipe],
  template: `
    <section class="amenity-modal-backdrop" role="presentation" (click)="requestCancel()">
      <section
        class="amenity-modal booking-policy-modal"
        role="dialog"
        aria-modal="true"
        [attr.aria-label]="setting ? ('hotelSettings.editBookingPolicy' | t) : ('hotelSettings.addBookingPolicy' | t)"
        (click)="$event.stopPropagation()"
      >
        <h2 class="amenity-modal-title">{{ setting ? ('hotelSettings.editBookingPolicy' | t) : ('hotelSettings.addBookingPolicy' | t) }}</h2>
        <form [formGroup]="form" class="amenity-dialog-form" (ngSubmit)="submit()">
          <section class="amenity-modal-body">
            <section class="booking-policy-dialog-grid">
              <label class="amenity-field span-full">
                <span>{{ 'master.hotel' | t }} *</span>
                <select class="amenity-select" formControlName="hotelId">
                  <option value="">{{ 'master.selectHotel' | t }}</option>
                  @for (hotel of hotels; track hotel.hotelId) {
                    <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                  }
                </select>
                @if (form.controls.hotelId.touched && form.controls.hotelId.invalid) {
                  <small class="amenity-error">{{ 'propertySetup.hotelRequired' | t }}</small>
                }
              </label>

              <label class="amenity-field">
                <span>{{ 'hotelSettings.idProofRequiredAt' | t }} *</span>
                <select class="amenity-select" formControlName="idProofRequiredAt">
                  @for (option of idProofAtOptions; track option) {
                    <option [value]="option">{{ 'hotelSettings.idProofAt.' + option | t }}</option>
                  }
                </select>
              </label>

              <label class="amenity-field">
                <span>{{ 'hotelSettings.minimumGuestAge' | t }} *</span>
                <input class="amenity-input" type="number" min="0" formControlName="minimumGuestAge" />
                @if (form.controls.minimumGuestAge.touched && form.controls.minimumGuestAge.invalid) {
                  <small class="amenity-error">{{ 'hotelSettings.ageInvalid' | t }}</small>
                }
              </label>

              <label class="amenity-field">
                <span>{{ 'hotelSettings.childAgeLimit' | t }}</span>
                <input class="amenity-input" type="number" min="0" formControlName="childAgeLimit" />
                @if (form.controls.childAgeLimit.touched && form.controls.childAgeLimit.invalid) {
                  <small class="amenity-error">{{ 'hotelSettings.childAgeInvalid' | t }}</small>
                }
              </label>

              <label class="amenity-field">
                <span>{{ 'hotelSettings.defaultCancellationPolicy' | t }}</span>
                <select class="amenity-select" formControlName="defaultCancellationPolicyId">
                  <option [ngValue]="null">{{ 'master.value.none' | t }}</option>
                  @for (policy of cancellationPolicies; track policy.id) {
                    <option [ngValue]="toNumber(policy.id)">{{ policy.name }}</option>
                  }
                </select>
              </label>

              <label class="amenity-field">
                <span>{{ 'hotelSettings.defaultNoShowPolicy' | t }}</span>
                <select class="amenity-select" formControlName="defaultNoShowPolicyId">
                  <option [ngValue]="null">{{ 'master.value.none' | t }}</option>
                  @for (policy of cancellationPolicies; track policy.id) {
                    <option [ngValue]="toNumber(policy.id)">{{ policy.name }}</option>
                  }
                </select>
              </label>

              <label class="amenity-field">
                <span>{{ 'common.status' | t }} *</span>
                <select class="amenity-select" formControlName="status">
                  @for (status of statusOptions; track status) {
                    <option [value]="status">{{ (status === 'Inactive' ? 'master.value.inactive' : 'master.value.active') | t }}</option>
                  }
                </select>
              </label>

              <section class="booking-policy-flags span-full" [attr.aria-label]="'hotelSettings.bookingPolicyFlags' | t">
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="idProofRequired" />
                  <span>{{ 'hotelSettings.idProofRequired' | t }} *</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="childrenAllowed" />
                  <span>{{ 'hotelSettings.childrenAllowed' | t }} *</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="petsAllowed" />
                  <span>{{ 'hotelSettings.petsAllowed' | t }} *</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="smokingAllowed" />
                  <span>{{ 'hotelSettings.smokingAllowed' | t }} *</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="unmarriedCouplesAllowed" />
                  <span>{{ 'hotelSettings.unmarriedCouplesAllowed' | t }} *</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="localIdAllowed" />
                  <span>{{ 'hotelSettings.localIdAllowed' | t }} *</span>
                </label>
              </section>

              <label class="amenity-field span-full">
                <span>{{ 'hotelSettings.termsAndConditions' | t }}</span>
                <textarea class="amenity-textarea" rows="4" formControlName="termsAndConditions"></textarea>
              </label>

              <label class="amenity-field span-full">
                <span>{{ 'hotelSettings.privacyPolicyText' | t }}</span>
                <textarea class="amenity-textarea" rows="4" formControlName="privacyPolicyText"></textarea>
              </label>
            </section>
          </section>

          <footer class="amenity-modal-actions">
            <button class="amenity-cancel-button" type="button" (click)="requestCancel()">{{ 'common.cancel' | t }}</button>
            <button class="amenity-primary-button" type="submit">{{ 'common.save' | t }}</button>
          </footer>
        </form>
      </section>
    </section>
  `,
  styles: [
    `
      .booking-policy-dialog-grid {
        display: grid;
        grid-template-columns: repeat(3, minmax(210px, 1fr));
        gap: 14px 18px;
      }

      .span-full {
        grid-column: 1 / -1;
      }

      .booking-policy-flags {
        display: grid;
        grid-template-columns: repeat(3, minmax(190px, 1fr));
        gap: 8px 16px;
        padding-top: 2px;
      }

      .amenity-textarea {
        min-height: 96px;
        resize: vertical;
      }

      @media (max-width: 900px) {
        .booking-policy-dialog-grid,
        .booking-policy-flags {
          grid-template-columns: repeat(2, minmax(190px, 1fr));
        }
      }

      @media (max-width: 680px) {
        .booking-policy-dialog-grid,
        .booking-policy-flags {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class BookingPolicySettingsDialogComponent implements OnChanges {
  @Input() setting: HotelBookingPolicySettingsRow | null = null;
  @Input() hotels: HotelPropertyListItem[] = [];
  @Input() cancellationPolicies: HotelPropertyLookup[] = [];
  @Output() saved = new EventEmitter<HotelBookingPolicySettingsRequest>();
  @Output() cancel = new EventEmitter<boolean>();

  private readonly fb = inject(FormBuilder);

  readonly statusOptions = HOTEL_BOOKING_POLICY_STATUS_OPTIONS;
  readonly idProofAtOptions = ID_PROOF_REQUIRED_AT_OPTIONS;

  readonly form = this.fb.group({
    hotelId: ['', Validators.required],
    idProofRequired: [true],
    idProofRequiredAt: ['CheckIn' as IdProofRequiredAt, Validators.required],
    minimumGuestAge: [18, [Validators.required, Validators.min(0)]],
    childrenAllowed: [true],
    childAgeLimit: [12 as number | null, Validators.min(0)],
    petsAllowed: [false],
    smokingAllowed: [false],
    unmarriedCouplesAllowed: [true],
    localIdAllowed: [true],
    defaultCancellationPolicyId: [null as number | null],
    defaultNoShowPolicyId: [null as number | null],
    termsAndConditions: [null as string | null, Validators.maxLength(4000)],
    privacyPolicyText: [null as string | null, Validators.maxLength(4000)],
    status: ['Active' as HotelBookingPolicySettingsStatus, Validators.required],
  });

  ngOnChanges(changes: SimpleChanges) {
    if (changes['setting']) this.resetForm();
  }

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saved.emit({
      hotelId: value.hotelId ?? '',
      idProofRequired: Boolean(value.idProofRequired),
      idProofRequiredAt: value.idProofRequiredAt ?? 'CheckIn',
      minimumGuestAge: value.minimumGuestAge ?? 18,
      childrenAllowed: Boolean(value.childrenAllowed),
      childAgeLimit: value.childrenAllowed ? value.childAgeLimit ?? null : null,
      petsAllowed: Boolean(value.petsAllowed),
      smokingAllowed: Boolean(value.smokingAllowed),
      unmarriedCouplesAllowed: Boolean(value.unmarriedCouplesAllowed),
      localIdAllowed: Boolean(value.localIdAllowed),
      defaultCancellationPolicyId: value.defaultCancellationPolicyId ?? null,
      defaultNoShowPolicyId: value.defaultNoShowPolicyId ?? null,
      termsAndConditions: value.termsAndConditions ?? null,
      privacyPolicyText: value.privacyPolicyText ?? null,
      status: value.status ?? 'Active',
    });
  }

  requestCancel() {
    this.cancel.emit(this.form.dirty);
  }

  toNumber(value: string) {
    return Number(value);
  }

  private resetForm() {
    const source = this.setting ?? createDefaultBookingPolicySettingsRequest();
    this.form.reset({
      hotelId: source.hotelId,
      idProofRequired: source.idProofRequired,
      idProofRequiredAt: normalizeIdProofRequiredAt(source.idProofRequiredAt),
      minimumGuestAge: source.minimumGuestAge,
      childrenAllowed: source.childrenAllowed,
      childAgeLimit: source.childAgeLimit ?? null,
      petsAllowed: source.petsAllowed,
      smokingAllowed: source.smokingAllowed,
      unmarriedCouplesAllowed: source.unmarriedCouplesAllowed,
      localIdAllowed: source.localIdAllowed,
      defaultCancellationPolicyId: source.defaultCancellationPolicyId ?? null,
      defaultNoShowPolicyId: source.defaultNoShowPolicyId ?? null,
      termsAndConditions: source.termsAndConditions ?? null,
      privacyPolicyText: source.privacyPolicyText ?? null,
      status: source.status === 'Inactive' ? 'Inactive' : 'Active',
    });
  }
}

function normalizeIdProofRequiredAt(value: string): IdProofRequiredAt {
  if (value === 'Booking' || value === 'Both') return value;
  return 'CheckIn';
}
