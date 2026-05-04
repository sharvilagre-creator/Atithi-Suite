import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { OwnerService } from '../../core/services/owner.service';

@Component({
  selector: 'app-hotel-detail-form',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <section class="mainTable-right legacy-hotel-detail">
      <section class="legacy-client-title-row">
        <h3>ADD A HOTEL</h3>
        <span><b>*</b> Indicates required fields .</span>
      </section>

      <form [formGroup]="form" (ngSubmit)="submit()" class="legacy-client-form">
        <section class="legacy-client-panel">
          <header class="legacy-client-panel-heading">
            <span class="legacy-accordion-marker"></span>
            Hotel Information
          </header>

          <section class="legacy-client-panel-body">
            <section class="legacy-client-left">
              <section class="legacy-client-columns">
                <section>
                  <section class="legacy-client-field">
                    <label class="required">Hotel Name:</label>
                    <input formControlName="name" />
                  </section>
                  <section class="legacy-client-field">
                    <label class="required">Hotel Code:</label>
                    <input formControlName="hotelCode" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Legal Name:</label>
                    <input formControlName="legalName" />
                  </section>
                  <section class="legacy-client-field">
                    <label class="required">Property Type:</label>
                    <select formControlName="trade">
                      <option>Hotel</option>
                      <option>Resort</option>
                      <option>Boutique Hotel</option>
                      <option>Serviced Apartment</option>
                      <option>Homestay</option>
                    </select>
                  </section>
                  <section class="legacy-client-field">
                    <label>Other:</label>
                    <input formControlName="other" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Star Rating:</label>
                    <input formControlName="starRating" type="number" min="1" max="5" />
                  </section>
                </section>

                <section>
                  <section class="legacy-client-field">
                    <label>Currency:</label>
                    <select formControlName="defaultCurrencyCode">
                      <option>INR</option>
                      <option>USD</option>
                      <option>EUR</option>
                      <option>GBP</option>
                    </select>
                  </section>
                  <section class="legacy-client-field">
                    <label>Time Zone:</label>
                    <select formControlName="timeZoneCode">
                      <option>Asia/Kolkata</option>
                      <option>UTC</option>
                      <option>America/New_York</option>
                      <option>Europe/London</option>
                    </select>
                  </section>
                  <section class="legacy-client-field">
                    <label>Language:</label>
                    <input formControlName="defaultLanguageCode" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Established:</label>
                    <input formControlName="establishedYear" type="number" min="1800" max="2100" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Website:</label>
                    <input formControlName="website" />
                  </section>
                </section>
              </section>

              <h4>Address 1</h4>
              <section class="legacy-client-columns">
                <section>
                  <section class="legacy-client-field">
                    <label>Address:</label>
                    <input formControlName="addressLine1" />
                  </section>
                  <section class="legacy-client-field">
                    <label class="required">City:</label>
                    <input formControlName="city" />
                  </section>
                </section>
                <section>
                  <section class="legacy-client-field">
                    <label>Street:</label>
                    <input formControlName="addressLine2" />
                  </section>
                  <section class="legacy-client-field">
                    <label class="required">State:</label>
                    <input formControlName="state" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Postal:</label>
                    <input formControlName="pincode" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Landmark:</label>
                    <input formControlName="landmark" />
                  </section>
                </section>
              </section>

              <h4>Contact Information</h4>
              <section class="legacy-client-columns">
                <section>
                  <section class="legacy-client-field">
                    <label>Mobile:</label>
                    <input formControlName="mobile" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Phone:</label>
                    <input formControlName="phone" />
                  </section>
                </section>
                <section>
                  <section class="legacy-client-field">
                    <label>Email:</label>
                    <input formControlName="email" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Reservations:</label>
                    <input formControlName="reservationEmail" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Support:</label>
                    <input formControlName="supportEmail" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Manager Mobile:</label>
                    <input formControlName="managerMobile" />
                  </section>
                </section>
              </section>

              <h4>Tax Registration</h4>
              <section class="legacy-client-columns">
                <section>
                  <section class="legacy-client-field">
                    <label>Tax Type:</label>
                    <select formControlName="taxationSystem">
                      <option>GST</option>
                      <option>PAN</option>
                      <option>FSSAI</option>
                      <option>Trade License</option>
                    </select>
                  </section>
                  <section class="legacy-client-field">
                    <label>Tax No.:</label>
                    <input formControlName="taxNo" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Business ID:</label>
                    <select formControlName="businessIdType">
                      <option>PAN</option>
                      <option>CIN</option>
                      <option>TAN</option>
                    </select>
                  </section>
                </section>
                <section>
                  <section class="legacy-client-field">
                    <label>ID Number:</label>
                    <input formControlName="businessIdNumber" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Billing Name:</label>
                    <input formControlName="legalBillingName" />
                  </section>
                  <section class="legacy-client-field">
                    <label>State Code:</label>
                    <input formControlName="stateCode" />
                  </section>
                </section>
              </section>

              <h4>Operational Settings</h4>
              <section class="legacy-client-columns">
                <section>
                  <section class="legacy-client-field">
                    <label>Check-In:</label>
                    <input formControlName="checkInTime" type="time" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Check-Out:</label>
                    <input formControlName="checkOutTime" type="time" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Min Nights:</label>
                    <input formControlName="minimumBookingNights" type="number" min="1" />
                  </section>
                </section>
                <section>
                  <section class="legacy-client-field">
                    <label>Advance Days:</label>
                    <input formControlName="advanceBookingDays" type="number" min="0" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Checkout Status:</label>
                    <select formControlName="defaultRoomStatusOnCheckout">
                      <option>Dirty</option>
                      <option>Clean</option>
                      <option>Inspection</option>
                    </select>
                  </section>
                  <section class="legacy-client-field legacy-client-checkbox-field">
                    <label>Same Day:</label>
                    <input formControlName="sameDayBookingAllowed" type="checkbox" />
                  </section>
                </section>
              </section>

              <h4>Booking & Billing</h4>
              <section class="legacy-client-columns">
                <section>
                  <section class="legacy-client-field legacy-client-checkbox-field">
                    <label>ID Proof:</label>
                    <input formControlName="idProofRequired" type="checkbox" />
                  </section>
                  <section class="legacy-client-field">
                    <label>ID Proof At:</label>
                    <select formControlName="idProofRequiredAt">
                      <option>Booking</option>
                      <option>CheckIn</option>
                      <option>Both</option>
                    </select>
                  </section>
                  <section class="legacy-client-field">
                    <label>Min Age:</label>
                    <input formControlName="minimumGuestAge" type="number" min="0" />
                  </section>
                </section>
                <section>
                  <section class="legacy-client-field legacy-client-checkbox-field">
                    <label>Tax:</label>
                    <input formControlName="taxApplicable" type="checkbox" />
                  </section>
                  <section class="legacy-client-field">
                    <label>Advance %:</label>
                    <input formControlName="defaultAdvancePercentage" type="number" min="0" max="100" />
                  </section>
                  <section class="legacy-client-field legacy-client-checkbox-field">
                    <label>Online Pay:</label>
                    <input formControlName="allowOnlinePayment" type="checkbox" />
                  </section>
                </section>
              </section>
            </section>

            <aside class="legacy-client-side">
              <label>Hotel Logo:</label>
              <img src="/assets/brand/atithi-logo-hz.png" alt="Hotel logo preview" />
              <section class="legacy-client-file-row">
                <button type="button">Browse</button>
                <span>No file chosen</span>
              </section>
              <button type="button" class="legacy-client-remove">REMOVE</button>
              <label>Comments:</label>
              <textarea formControlName="comments"></textarea>
            </aside>
          </section>
        </section>

        <section class="legacy-client-actions">
          <section>
            <button type="submit" class="legacy-client-save" [disabled]="saving()">
              @if (saving()) { Saving... } @else { Save }
            </button>
            <button type="button" class="legacy-client-cancel">Cancel</button>
          </section>
        </section>

        @if (message()) {
          <section class="legacy-company-message">{{ message() }}</section>
        }
        @if (error()) {
          <section class="legacy-company-error">{{ error() }}</section>
        }
      </form>
    </section>
  `,
})
export class HotelDetailFormComponent {
  private readonly fb = inject(FormBuilder);
  private readonly ownerService = inject(OwnerService);

  readonly saving = signal(false);
  readonly message = signal<string | null>(null);
  readonly error = signal<string | null>(null);

  readonly form = this.fb.nonNullable.group({
    hotelCode: ['HTL001', Validators.required],
    name: ['Sunshine Grand Hotel', Validators.required],
    legalName: ['Sunshine Grand Hospitality Pvt Ltd'],
    starRating: [4],
    establishedYear: [2016],
    defaultCurrencyCode: ['INR'],
    timeZoneCode: ['Asia/Kolkata'],
    defaultLanguageCode: ['en-IN'],
    addressLine1: ['Hotel Sai Ashirwad'],
    addressLine2: ['Hotel Sai Ashirwad'],
    landmark: ['Central Mall'],
    city: ['Pune', Validators.required],
    pincode: [''],
    country: ['India'],
    taxationSystem: ['GST'],
    taxNo: ['27ABCDE1234F1Z5'],
    businessIdType: ['PAN'],
    businessIdNumber: ['ABCDE1234F'],
    legalBillingName: ['Sunshine Grand Hospitality Pvt Ltd'],
    stateCode: ['27'],
    state: ['Maharashtra', Validators.required],
    mobile: ['+91-20-4000-1000'],
    phone: [''],
    email: ['info@sunshinehotel.com'],
    reservationEmail: ['reservations@sunshinehotel.com'],
    supportEmail: ['support@sunshinehotel.com'],
    managerMobile: ['+91-90000-11000'],
    website: ['https://www.sunshinehotel.com'],
    trade: ['Hotel'],
    other: [''],
    checkInTime: ['14:00'],
    checkOutTime: ['11:00'],
    minimumBookingNights: [1],
    advanceBookingDays: [365],
    sameDayBookingAllowed: [true],
    defaultRoomStatusOnCheckout: ['Dirty'],
    idProofRequired: [true],
    idProofRequiredAt: ['Both'],
    minimumGuestAge: [18],
    taxApplicable: [true],
    defaultAdvancePercentage: [25],
    allowOnlinePayment: [true],
    comments: [''],
  });

  submit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.message.set(null);
    this.error.set(null);

    this.ownerService.createHotel({
      hotelCode: value.hotelCode,
      name: value.name,
      legalName: value.legalName,
      propertyTypeCode: value.trade,
      description: value.comments || `${value.trade} ${value.website}`.trim(),
      starRating: Number(value.starRating),
      establishedYear: Number(value.establishedYear) || undefined,
      defaultCurrencyCode: value.defaultCurrencyCode,
      timeZoneCode: value.timeZoneCode,
      defaultLanguageCode: value.defaultLanguageCode,
      checkInTime: `${value.checkInTime}:00`,
      checkOutTime: `${value.checkOutTime}:00`,
      minimumBookingNights: Number(value.minimumBookingNights) || 1,
      advanceBookingDays: Number(value.advanceBookingDays) || undefined,
      sameDayBookingAllowed: value.sameDayBookingAllowed,
      autoRoomAssignment: true,
      overbookingAllowed: false,
      housekeepingRequiredBeforeCheckIn: true,
      defaultRoomStatusOnCheckout: value.defaultRoomStatusOnCheckout,
      addressType: 'Physical',
      addressLine1: value.addressLine1,
      addressLine2: value.addressLine2,
      landmark: value.landmark,
      city: value.city,
      state: value.state,
      country: value.country,
      pincode: value.pincode,
      primaryPhone: value.mobile,
      alternatePhone: value.phone,
      whatsAppNumber: value.mobile,
      primaryEmail: value.email,
      reservationEmail: value.reservationEmail,
      supportEmail: value.supportEmail,
      websiteUrl: value.website,
      managerMobile: value.managerMobile,
      taxRegistrationType: value.taxationSystem,
      taxRegistrationNumber: value.taxNo,
      businessIdType: value.businessIdType,
      businessIdNumber: value.businessIdNumber,
      legalBillingName: value.legalBillingName,
      placeOfSupply: value.state,
      stateCode: value.stateCode,
      taxApplicable: value.taxApplicable,
      defaultAdvancePercentage: Number(value.defaultAdvancePercentage) || undefined,
      allowPayAtHotel: true,
      allowOnlinePayment: value.allowOnlinePayment,
      allowPartialPayment: true,
      idProofRequired: value.idProofRequired,
      idProofRequiredAt: value.idProofRequiredAt,
      minimumGuestAge: Number(value.minimumGuestAge) || 18,
      childrenAllowed: true,
      childAgeLimit: 12,
      petsAllowed: false,
      smokingAllowed: false,
      unmarriedCouplesAllowed: true,
      localIdAllowed: true,
      logoFileName: 'logo.png',
      logoFileUrl: '/uploads/hotels/1/logo.png',
      sendBookingConfirmationEmail: true,
      sendBookingConfirmationSms: true,
      sendBookingConfirmationWhatsApp: true,
      senderEmailName: value.name,
      replyToEmail: value.reservationEmail || value.email,
      whatsAppBusinessNumber: value.mobile,
      amenityIds: [],
    }).subscribe({
      next: () => {
        this.message.set('Company Created successfully. New Company has been successfully created.');
        this.saving.set(false);
      },
      error: err => {
        this.error.set(err?.error?.message ?? 'Failed to create hotel entry.');
        this.saving.set(false);
      },
    });
  }
}
