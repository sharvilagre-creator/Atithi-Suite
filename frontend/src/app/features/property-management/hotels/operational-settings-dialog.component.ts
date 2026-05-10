import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import type { HotelPropertyListItem } from '../../../core/models/hotel-property.model';
import {
  CHECKOUT_ROOM_STATUS_OPTIONS,
  HOTEL_OPERATIONAL_SETTINGS_STATUS_OPTIONS,
  createDefaultOperationalSettingsRequest,
  type HotelOperationalSettingsRequest,
  type HotelOperationalSettingsRow,
} from '../../../core/models/hotel-operational-settings.model';

@Component({
  selector: 'app-operational-settings-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="amenity-modal-backdrop" role="presentation" (click)="requestCancel()">
      <section
        class="amenity-modal operational-settings-modal"
        role="dialog"
        aria-modal="true"
        [attr.aria-label]="setting ? 'Edit Hotel Operational Settings' : 'Add Hotel Operational Settings'"
        (click)="$event.stopPropagation()"
      >
        <h2 class="amenity-modal-title">{{ setting ? 'Edit Hotel Operational Settings' : 'Add Hotel Operational Settings' }}</h2>
        <form [formGroup]="form" class="amenity-dialog-form" (ngSubmit)="submit()">
          <section class="amenity-modal-body">
            <section class="operational-dialog-grid">
              <label class="amenity-field span-2">
                <span>Hotel</span>
                <select class="amenity-select" formControlName="hotelId">
                  <option value="">Select Hotel</option>
                  @for (hotel of hotels; track hotel.hotelId) {
                    <option [value]="hotel.hotelId">{{ hotel.hotelName }} ({{ hotel.hotelCode }})</option>
                  }
                </select>
                @if (form.controls.hotelId.touched && form.controls.hotelId.invalid) {
                  <small class="amenity-error">Hotel is required</small>
                }
              </label>

              <label class="amenity-field">
                <span>Default Check-in Time</span>
                <input class="amenity-input" type="time" formControlName="defaultCheckInTime" />
                @if (form.controls.defaultCheckInTime.touched && form.controls.defaultCheckInTime.invalid) {
                  <small class="amenity-error">Check-in time is required</small>
                }
              </label>

              <label class="amenity-field">
                <span>Default Checkout Time</span>
                <input class="amenity-input" type="time" formControlName="defaultCheckoutTime" />
                @if (form.controls.defaultCheckoutTime.touched && form.controls.defaultCheckoutTime.invalid) {
                  <small class="amenity-error">Checkout time is required</small>
                }
              </label>

              <label class="amenity-field">
                <span>Minimum Booking Nights</span>
                <input class="amenity-input" type="number" min="1" formControlName="minimumBookingNights" />
                @if (form.controls.minimumBookingNights.touched && form.controls.minimumBookingNights.invalid) {
                  <small class="amenity-error">Minimum nights must be at least 1</small>
                }
              </label>

              <label class="amenity-field">
                <span>Maximum Booking Nights</span>
                <input class="amenity-input" type="number" min="1" formControlName="maximumBookingNights" />
                @if (form.controls.maximumBookingNights.touched && form.controls.maximumBookingNights.invalid) {
                  <small class="amenity-error">Maximum nights must be at least minimum nights</small>
                }
              </label>

              <label class="amenity-field">
                <span>Advance Booking Days</span>
                <input class="amenity-input" type="number" min="0" formControlName="advanceBookingDays" />
                @if (form.controls.advanceBookingDays.touched && form.controls.advanceBookingDays.invalid) {
                  <small class="amenity-error">Advance days must be 0 or more</small>
                }
              </label>

              <label class="amenity-field">
                <span>Default Room Status on Checkout</span>
                <select class="amenity-select" formControlName="defaultRoomStatusOnCheckout">
                  @for (status of roomStatusOptions; track status) {
                    <option [value]="status">{{ status }}</option>
                  }
                </select>
              </label>

              <label class="amenity-field">
                <span>Status</span>
                <select class="amenity-select" formControlName="status">
                  @for (status of statusOptions; track status) {
                    <option [value]="status">{{ status }}</option>
                  }
                </select>
              </label>

              <section class="operational-flags span-2" aria-label="Operational flags">
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="earlyCheckInAllowed" />
                  <span>Early Check-in Allowed</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="lateCheckoutAllowed" />
                  <span>Late Checkout Allowed</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="sameDayBookingAllowed" />
                  <span>Same Day Booking Allowed</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="autoRoomAssignment" />
                  <span>Auto Room Assignment</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="overbookingAllowed" />
                  <span>Overbooking Allowed</span>
                </label>
                <label class="amenity-check-label">
                  <input type="checkbox" formControlName="housekeepingRequiredBeforeCheckIn" />
                  <span>Housekeeping Required Before Check-in</span>
                </label>
              </section>
            </section>
          </section>

          <footer class="amenity-modal-actions">
            <button class="amenity-cancel-button" type="button" (click)="requestCancel()">Cancel</button>
            <button class="amenity-primary-button" type="submit">Save</button>
          </footer>
        </form>
      </section>
    </section>
  `,
  styles: [
    `
      .operational-dialog-grid {
        display: grid;
        grid-template-columns: repeat(3, minmax(210px, 1fr));
        gap: 14px 18px;
      }

      .span-2 {
        grid-column: 1 / -1;
      }

      .operational-flags {
        display: grid;
        grid-template-columns: repeat(3, minmax(190px, 1fr));
        gap: 8px 16px;
        padding-top: 2px;
      }

      @media (max-width: 900px) {
        .operational-dialog-grid,
        .operational-flags {
          grid-template-columns: repeat(2, minmax(190px, 1fr));
        }
      }

      @media (max-width: 680px) {
        .operational-dialog-grid,
        .operational-flags {
          grid-template-columns: 1fr;
        }
      }
    `,
  ],
})
export class OperationalSettingsDialogComponent implements OnChanges {
  @Input() setting: HotelOperationalSettingsRow | null = null;
  @Input() hotels: HotelPropertyListItem[] = [];
  @Output() saved = new EventEmitter<HotelOperationalSettingsRequest>();
  @Output() cancel = new EventEmitter<boolean>();

  private readonly fb = inject(FormBuilder);

  readonly statusOptions = HOTEL_OPERATIONAL_SETTINGS_STATUS_OPTIONS;
  readonly roomStatusOptions = CHECKOUT_ROOM_STATUS_OPTIONS;

  readonly form = this.fb.group({
    hotelId: ['', Validators.required],
    defaultCheckInTime: ['14:00', Validators.required],
    defaultCheckoutTime: ['11:00', Validators.required],
    earlyCheckInAllowed: [false],
    lateCheckoutAllowed: [false],
    minimumBookingNights: [1, [Validators.required, Validators.min(1)]],
    maximumBookingNights: [null as number | null, Validators.min(1)],
    advanceBookingDays: [null as number | null, Validators.min(0)],
    sameDayBookingAllowed: [true],
    autoRoomAssignment: [true],
    overbookingAllowed: [false],
    housekeepingRequiredBeforeCheckIn: [true],
    defaultRoomStatusOnCheckout: ['Dirty', Validators.required],
    status: ['Active' as 'Active' | 'Inactive', Validators.required],
  });

  ngOnChanges(changes: SimpleChanges) {
    if (changes['setting']) this.resetForm();
  }

  submit() {
    const minimum = this.form.controls.minimumBookingNights.value ?? 1;
    const maximum = this.form.controls.maximumBookingNights.value;
    if (maximum !== null && maximum !== undefined && maximum < minimum) {
      this.form.controls.maximumBookingNights.setErrors({ range: true });
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saved.emit({
      hotelId: value.hotelId ?? '',
      defaultCheckInTime: value.defaultCheckInTime ?? '14:00',
      defaultCheckoutTime: value.defaultCheckoutTime ?? '11:00',
      earlyCheckInAllowed: Boolean(value.earlyCheckInAllowed),
      lateCheckoutAllowed: Boolean(value.lateCheckoutAllowed),
      minimumBookingNights: value.minimumBookingNights ?? 1,
      maximumBookingNights: value.maximumBookingNights ?? null,
      advanceBookingDays: value.advanceBookingDays ?? null,
      sameDayBookingAllowed: Boolean(value.sameDayBookingAllowed),
      autoRoomAssignment: Boolean(value.autoRoomAssignment),
      overbookingAllowed: Boolean(value.overbookingAllowed),
      housekeepingRequiredBeforeCheckIn: Boolean(value.housekeepingRequiredBeforeCheckIn),
      defaultRoomStatusOnCheckout: value.defaultRoomStatusOnCheckout ?? 'Dirty',
      status: value.status ?? 'Active',
    });
  }

  requestCancel() {
    this.cancel.emit(this.form.dirty);
  }

  private resetForm() {
    const source = this.setting ?? createDefaultOperationalSettingsRequest();
    this.form.reset({
      hotelId: source.hotelId,
      defaultCheckInTime: source.defaultCheckInTime,
      defaultCheckoutTime: source.defaultCheckoutTime,
      earlyCheckInAllowed: source.earlyCheckInAllowed,
      lateCheckoutAllowed: source.lateCheckoutAllowed,
      minimumBookingNights: source.minimumBookingNights,
      maximumBookingNights: source.maximumBookingNights ?? null,
      advanceBookingDays: source.advanceBookingDays ?? null,
      sameDayBookingAllowed: source.sameDayBookingAllowed,
      autoRoomAssignment: source.autoRoomAssignment,
      overbookingAllowed: source.overbookingAllowed,
      housekeepingRequiredBeforeCheckIn: source.housekeepingRequiredBeforeCheckIn,
      defaultRoomStatusOnCheckout: source.defaultRoomStatusOnCheckout,
      status: source.status === 'Inactive' ? 'Inactive' : 'Active',
    });
  }
}
