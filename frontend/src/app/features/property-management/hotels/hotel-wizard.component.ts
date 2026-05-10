import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import {
  HOTEL_PROPERTY_VALIDATION,
  type CreateHotelWizardRequest,
  type HotelBuildingRequest,
  type HotelPropertyLookup,
  type HotelSaveMode,
  createDefaultHotelWizardRequest,
} from '../../../core/models/hotel-property.model';
import { HotelLookupService } from '../../../core/services/hotel-lookup.service';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';

@Component({
  selector: 'app-hotel-wizard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  styleUrl: './hotel-wizard.component.css',
  template: `
    <section class="amenity-panel hotel-form-panel">
      <header class="hotel-form-title">
        <h3>{{ isEditMode() ? 'Edit Hotel' : 'Add Hotel' }}</h3>
        <a [routerLink]="isEditMode() ? '../../' : '../'" class="amenity-row-action">Back</a>
      </header>

      <nav class="hotel-form-tabs" aria-label="Hotel creation tabs">
        @for (tab of tabs; track tab.key; let index = $index) {
          <button type="button" [class.active]="tab.key === activeTab()" (click)="activeTab.set(tab.key)">
            {{ index + 1 }}. {{ tab.label }}
          </button>
        }
      </nav>

      @if (message()) {
        <p class="hotel-message" [class.error]="messageType() === 'error'">{{ message() }}</p>
      }

      <form class="hotel-form" #hotelForm="ngForm" (ngSubmit)="save('Draft')">
        @if (activeTab() === 'basic') {
          <section class="hotel-section">
            <h4>Basic Details</h4>
            <section class="hotel-field-grid">
              <label class="amenity-field"><span>Hotel Code <b>*</b></span><input class="amenity-input" name="hotelCode" required maxlength="30" [(ngModel)]="draft.hotel.hotelCode" /></label>
              <label class="amenity-field"><span>Hotel Name <b>*</b></span><input class="amenity-input" name="hotelName" required maxlength="200" [(ngModel)]="draft.hotel.hotelName" /></label>
              <label class="amenity-field"><span>Legal Name</span><input class="amenity-input" name="legalName" maxlength="250" [(ngModel)]="draft.hotel.legalName" /></label>
              <label class="amenity-field"><span>Property Type <b>*</b></span><select class="amenity-select" name="propertyTypeId" required [(ngModel)]="draft.hotel.propertyTypeId"><option [ngValue]="undefined">Select</option>@for (item of propertyTypes(); track item.id) { <option [ngValue]="+item.id">{{ item.name }}</option> }</select></label>
              <label class="amenity-field"><span>Star Rating</span><select class="amenity-select" name="starRating" [(ngModel)]="draft.hotel.starRating"><option [ngValue]="undefined">Select</option>@for (rating of [1, 2, 3, 4, 5]; track rating) { <option [ngValue]="rating">{{ rating }} Star</option> }</select></label>
              <label class="amenity-field"><span>Established Year</span><input class="amenity-input" type="number" name="establishedYear" min="1800" [max]="currentYear" [(ngModel)]="draft.hotel.establishedYear" /></label>
              <label class="amenity-field"><span>Default Currency <b>*</b></span><select class="amenity-select" name="defaultCurrencyCode" required [(ngModel)]="draft.hotel.defaultCurrencyCode">@for (item of currencies(); track item.id) { <option [ngValue]="item.code">{{ item.code }} - {{ item.name }}</option> }</select></label>
              <label class="amenity-field"><span>Time Zone <b>*</b></span><select class="amenity-select" name="timeZoneCode" required [(ngModel)]="draft.hotel.timeZoneCode">@for (item of timeZones(); track item.id) { <option [ngValue]="item.code">{{ item.code }}</option> }</select></label>
              <label class="amenity-field"><span>Default Language <b>*</b></span><select class="amenity-select" name="defaultLanguageCode" required [(ngModel)]="draft.hotel.defaultLanguageCode"><option value="en-IN">English (India)</option><option value="en-US">English (US)</option><option value="hi-IN">Hindi</option></select></label>
              <label class="amenity-field"><span>Status <b>*</b></span><select class="amenity-select" name="status" required [(ngModel)]="draft.hotel.status">@for (status of statusOptions; track status) { <option [value]="status">{{ status }}</option> }</select></label>
              <label class="hotel-check"><input type="checkbox" name="isDefaultHotel" [(ngModel)]="draft.hotel.isDefaultHotel" /> <span>Is Default Hotel</span></label>
            </section>
            <label class="amenity-field wide"><span>Description</span><textarea class="amenity-input" name="description" rows="4" [(ngModel)]="draft.hotel.description"></textarea></label>
            <label class="amenity-field wide"><span>Remarks</span><textarea class="amenity-input" name="remarks" rows="3" [(ngModel)]="draft.hotel.remarks"></textarea></label>
          </section>
        }

        @if (activeTab() === 'address') {
          <section class="hotel-section">
            <h4>Address & Contact</h4>
            <section class="hotel-field-grid">
              <label class="amenity-field"><span>Address Line 1 <b>*</b></span><input class="amenity-input" name="addressLine1" required maxlength="300" [(ngModel)]="draft.address.addressLine1" /></label>
              <label class="amenity-field"><span>Address Line 2</span><input class="amenity-input" name="addressLine2" maxlength="300" [(ngModel)]="draft.address.addressLine2" /></label>
              <label class="amenity-field"><span>Landmark</span><input class="amenity-input" name="landmark" maxlength="200" [(ngModel)]="draft.address.landmark" /></label>
              <label class="amenity-field"><span>City <b>*</b></span><input class="amenity-input" name="city" required maxlength="100" [(ngModel)]="draft.address.city" /></label>
              <label class="amenity-field"><span>State <b>*</b></span><input class="amenity-input" name="state" required maxlength="100" [(ngModel)]="draft.address.state" /></label>
              <label class="amenity-field"><span>Country <b>*</b></span><input class="amenity-input" name="country" required maxlength="100" [(ngModel)]="draft.address.country" /></label>
              <label class="amenity-field"><span>Postal Code <b>*</b></span><input class="amenity-input" name="postalCode" required maxlength="20" [(ngModel)]="draft.address.postalCode" /></label>
              <label class="amenity-field"><span>Latitude</span><input class="amenity-input" type="number" name="latitude" min="-90" max="90" [(ngModel)]="draft.address.latitude" /></label>
              <label class="amenity-field"><span>Longitude</span><input class="amenity-input" type="number" name="longitude" min="-180" max="180" [(ngModel)]="draft.address.longitude" /></label>
              <label class="amenity-field"><span>Map URL</span><input class="amenity-input" name="mapUrl" maxlength="1000" [(ngModel)]="draft.address.mapUrl" /></label>
              <label class="amenity-field"><span>Primary Phone <b>*</b></span><input class="amenity-input" name="primaryPhone" required maxlength="30" [(ngModel)]="draft.contacts.primaryPhone" /></label>
              <label class="amenity-field"><span>Primary Email <b>*</b></span><input class="amenity-input" type="email" name="primaryEmail" required maxlength="254" [(ngModel)]="draft.contacts.primaryEmail" /></label>
              <label class="amenity-field"><span>Reservation Email</span><input class="amenity-input" type="email" name="reservationEmail" maxlength="254" [(ngModel)]="draft.contacts.reservationEmail" /></label>
              <label class="amenity-field"><span>WhatsApp Number</span><input class="amenity-input" name="whatsAppNumber" maxlength="30" [(ngModel)]="draft.contacts.whatsAppNumber" /></label>
              <label class="amenity-field"><span>Website URL</span><input class="amenity-input" type="url" name="websiteUrl" [(ngModel)]="draft.contacts.websiteUrl" /></label>
              <label class="amenity-field"><span>Contact Person Name</span><input class="amenity-input" name="contactPersonName" maxlength="150" [(ngModel)]="draft.contacts.contactPersonName" /></label>
            </section>
          </section>
        }

        @if (activeTab() === 'operations') {
          <section class="hotel-section">
            <h4>Operational Settings</h4>
            <section class="hotel-field-grid">
              <label class="amenity-field"><span>Default Check-in Time <b>*</b></span><input class="amenity-input" type="time" name="defaultCheckInTime" required [(ngModel)]="draft.operationalSettings.defaultCheckInTime" /></label>
              <label class="amenity-field"><span>Default Checkout Time <b>*</b></span><input class="amenity-input" type="time" name="defaultCheckoutTime" required [(ngModel)]="draft.operationalSettings.defaultCheckoutTime" /></label>
              <label class="amenity-field"><span>Minimum Booking Nights <b>*</b></span><input class="amenity-input" type="number" name="minimumBookingNights" min="1" required [(ngModel)]="draft.operationalSettings.minimumBookingNights" /></label>
              <label class="amenity-field"><span>Maximum Booking Nights</span><input class="amenity-input" type="number" name="maximumBookingNights" min="1" [(ngModel)]="draft.operationalSettings.maximumBookingNights" /></label>
              <label class="amenity-field"><span>Default Room Status on Checkout <b>*</b></span><select class="amenity-select" name="defaultRoomStatusOnCheckout" required [(ngModel)]="draft.operationalSettings.defaultRoomStatusOnCheckout"><option>Dirty</option><option>Clean</option><option>Inspection</option><option>Maintenance</option></select></label>
              <label class="hotel-check"><input type="checkbox" name="sameDayBookingAllowed" [(ngModel)]="draft.operationalSettings.sameDayBookingAllowed" /> <span>Same Day Booking Allowed</span></label>
              <label class="hotel-check"><input type="checkbox" name="autoRoomAssignment" [(ngModel)]="draft.operationalSettings.autoRoomAssignment" /> <span>Auto Room Assignment</span></label>
              <label class="hotel-check"><input type="checkbox" name="overbookingAllowed" [(ngModel)]="draft.operationalSettings.overbookingAllowed" /> <span>Overbooking Allowed</span></label>
              <label class="hotel-check"><input type="checkbox" name="housekeepingRequiredBeforeCheckIn" [(ngModel)]="draft.operationalSettings.housekeepingRequiredBeforeCheckIn" /> <span>Housekeeping Required Before Check-in</span></label>
            </section>

            <h4>Booking Policy</h4>
            <section class="hotel-field-grid">
              <label class="hotel-check"><input type="checkbox" name="idProofRequired" [(ngModel)]="draft.bookingPolicy.idProofRequired" /> <span>ID Proof Required *</span></label>
              <label class="amenity-field"><span>ID Proof Required At <b>*</b></span><select class="amenity-select" name="idProofRequiredAt" [disabled]="!draft.bookingPolicy.idProofRequired" [(ngModel)]="draft.bookingPolicy.idProofRequiredAt">@for (option of idProofOptions; track option) { <option [value]="option">{{ option }}</option> }</select></label>
              <label class="amenity-field"><span>Minimum Guest Age <b>*</b></span><input class="amenity-input" type="number" name="minimumGuestAge" min="0" required [(ngModel)]="draft.bookingPolicy.minimumGuestAge" /></label>
              <label class="hotel-check"><input type="checkbox" name="childrenAllowed" [(ngModel)]="draft.bookingPolicy.childrenAllowed" /> <span>Children Allowed</span></label>
              <label class="amenity-field"><span>Child Age Limit</span><input class="amenity-input" type="number" name="childAgeLimit" min="0" [disabled]="!draft.bookingPolicy.childrenAllowed" [(ngModel)]="draft.bookingPolicy.childAgeLimit" /></label>
              <label class="hotel-check"><input type="checkbox" name="petsAllowed" [(ngModel)]="draft.bookingPolicy.petsAllowed" /> <span>Pets Allowed</span></label>
              <label class="hotel-check"><input type="checkbox" name="smokingAllowed" [(ngModel)]="draft.bookingPolicy.smokingAllowed" /> <span>Smoking Allowed</span></label>
              <label class="hotel-check"><input type="checkbox" name="unmarriedCouplesAllowed" [(ngModel)]="draft.bookingPolicy.unmarriedCouplesAllowed" /> <span>Unmarried Couples Allowed</span></label>
              <label class="hotel-check"><input type="checkbox" name="localIdAllowed" [(ngModel)]="draft.bookingPolicy.localIdAllowed" /> <span>Local ID Allowed</span></label>
              <label class="amenity-field"><span>Default Cancellation Policy</span><select class="amenity-select" name="defaultCancellationPolicyId" [(ngModel)]="draft.bookingPolicy.defaultCancellationPolicyId"><option [ngValue]="undefined">Free cancellation 24 hours</option></select></label>
              <label class="amenity-field"><span>Default No-show Policy</span><select class="amenity-select" name="defaultNoShowPolicyId" [(ngModel)]="draft.bookingPolicy.defaultNoShowPolicyId"><option [ngValue]="undefined">One night charge</option></select></label>
            </section>
            <label class="amenity-field wide"><span>Terms and Conditions</span><textarea class="amenity-input" name="termsAndConditions" rows="4" [(ngModel)]="draft.bookingPolicy.termsAndConditions"></textarea></label>
            <label class="amenity-field wide"><span>Privacy Policy</span><textarea class="amenity-input" name="privacyPolicyText" rows="4" [(ngModel)]="draft.bookingPolicy.privacyPolicyText"></textarea></label>
          </section>
        }

        @if (activeTab() === 'billing') {
          <section class="hotel-section">
            <h4>Billing Settings</h4>
            <section class="hotel-field-grid">
              <label class="amenity-field"><span>Default Payment Method</span><select class="amenity-select" name="defaultPaymentMethodId" [(ngModel)]="draft.billingSettings.defaultPaymentMethodId"><option [ngValue]="undefined">Select</option>@for (item of paymentMethods(); track item.id) { <option [ngValue]="+item.id">{{ item.name }}</option> }</select></label>
              <label class="hotel-check"><input type="checkbox" name="taxApplicable" [(ngModel)]="draft.billingSettings.taxApplicable" /> <span>Tax Applicable *</span></label>
              <label class="amenity-field"><span>Default Tax Profile</span><select class="amenity-select" name="defaultTaxProfileId" [disabled]="!draft.billingSettings.taxApplicable" [(ngModel)]="draft.billingSettings.defaultTaxProfileId"><option [ngValue]="undefined">Select</option>@for (item of taxProfiles(); track item.id) { <option [ngValue]="+item.id">{{ item.name }}</option> }</select></label>
              <label class="hotel-check"><input type="checkbox" name="advancePaymentRequired" [(ngModel)]="draft.billingSettings.advancePaymentRequired" /> <span>Advance Payment Required *</span></label>
              <label class="amenity-field"><span>Default Advance Percentage</span><input class="amenity-input" type="number" name="defaultAdvancePercentage" min="0" max="100" [disabled]="!draft.billingSettings.advancePaymentRequired" [(ngModel)]="draft.billingSettings.defaultAdvancePercentage" /></label>
              <label class="hotel-check"><input type="checkbox" name="allowPayAtHotel" [(ngModel)]="draft.billingSettings.allowPayAtHotel" /> <span>Allow Pay at Hotel *</span></label>
              <label class="hotel-check"><input type="checkbox" name="allowOnlinePayment" [(ngModel)]="draft.billingSettings.allowOnlinePayment" /> <span>Allow Online Payment *</span></label>
              <label class="hotel-check"><input type="checkbox" name="allowPartialPayment" [(ngModel)]="draft.billingSettings.allowPartialPayment" /> <span>Allow Partial Payment *</span></label>
              <label class="amenity-field"><span>Status</span><select class="amenity-select" name="billingStatus" [(ngModel)]="draft.billingSettings.status"><option>Active</option><option>Inactive</option></select></label>
            </section>
            <label class="amenity-field wide"><span>Invoice Footer Text</span><textarea class="amenity-input" name="invoiceFooterText" rows="3" [(ngModel)]="draft.billingSettings.invoiceFooterText"></textarea></label>
            <label class="amenity-field wide"><span>Receipt Footer Text</span><textarea class="amenity-input" name="receiptFooterText" rows="3" [(ngModel)]="draft.billingSettings.receiptFooterText"></textarea></label>

            <h4>Tax Registration</h4>
            <section class="tax-actions"><button class="amenity-primary-button" type="button" (click)="addTaxRegistration()">Add Tax Registration</button></section>
            @for (tax of draft.taxRegistrations; track $index; let index = $index) {
              <section class="hotel-field-grid tax-card">
                <label class="amenity-field"><span>Tax Registration Type <b>*</b></span><select class="amenity-select" [name]="'taxType' + index" [(ngModel)]="tax.taxRegistrationType"><option>GST</option><option>VAT</option><option>SalesTax</option><option>TourismTax</option><option>ServiceTax</option><option>PAN</option><option>FSSAI</option><option>TradeLicense</option></select></label>
                <label class="amenity-field"><span>Tax Registration Number <b>*</b></span><input class="amenity-input" [name]="'taxNo' + index" [(ngModel)]="tax.taxRegistrationNumber" /></label>
                <label class="amenity-field"><span>Business ID Type</span><select class="amenity-select" [name]="'businessType' + index" [(ngModel)]="tax.businessIdType"><option [ngValue]="undefined">Select</option><option>PAN</option><option>FSSAI</option><option>TradeLicense</option></select></label>
                <label class="amenity-field"><span>Business ID Number</span><input class="amenity-input" [name]="'businessNo' + index" [(ngModel)]="tax.businessIdNumber" /></label>
                <label class="amenity-field"><span>Legal Billing Name</span><input class="amenity-input" [name]="'legalBillingName' + index" [(ngModel)]="tax.legalBillingName" /></label>
                <label class="amenity-field"><span>Place of Supply</span><input class="amenity-input" [name]="'placeOfSupply' + index" [(ngModel)]="tax.placeOfSupply" /></label>
                <label class="amenity-field"><span>State Code</span><input class="amenity-input" [name]="'stateCode' + index" [(ngModel)]="tax.stateCode" /></label>
                <label class="amenity-field"><span>Effective From</span><input class="amenity-input" type="date" [name]="'effectiveFrom' + index" [(ngModel)]="tax.effectiveFrom" /></label>
                <label class="amenity-field"><span>Effective To</span><input class="amenity-input" type="date" [name]="'effectiveTo' + index" [(ngModel)]="tax.effectiveTo" /></label>
                <label class="hotel-check"><input type="checkbox" [name]="'taxDefault' + index" [(ngModel)]="tax.isDefault" /> <span>Is Default</span></label>
                <label class="amenity-field"><span>Status</span><select class="amenity-select" [name]="'taxStatus' + index" [(ngModel)]="tax.status"><option>Active</option><option>Inactive</option></select></label>
                <button class="amenity-row-action warn" type="button" (click)="removeTaxRegistration(index)">Remove</button>
              </section>
            }
          </section>
        }

        @if (activeTab() === 'sequences') {
          <section class="hotel-section">
            <h4>Number Sequences</h4>
            <section class="amenity-table-wrap">
              <section class="amenity-table-scroll">
                <table class="amenity-grid hotel-sequence-grid">
                  <thead><tr><th>Sequence Type</th><th>Prefix</th><th>Current No</th><th>Length</th><th>Reset</th><th>Preview</th></tr></thead>
                  <tbody>
                    @for (sequence of draft.numberSequences; track sequence.sequenceType) {
                      <tr>
                        <td>{{ sequence.sequenceType }}</td>
                        <td><input class="amenity-input compact" [name]="sequence.sequenceType + 'Prefix'" [(ngModel)]="sequence.prefix" /></td>
                        <td><input class="amenity-input compact" type="number" min="0" [name]="sequence.sequenceType + 'Current'" [(ngModel)]="sequence.currentNumber" /></td>
                        <td><input class="amenity-input compact" type="number" min="3" max="10" [name]="sequence.sequenceType + 'Length'" [(ngModel)]="sequence.numberLength" /></td>
                        <td><select class="amenity-select compact" [name]="sequence.sequenceType + 'Reset'" [(ngModel)]="sequence.resetFrequency">@for (option of resetOptions; track option) { <option [value]="option">{{ option }}</option> }</select></td>
                        <td>{{ preview(sequence) }}</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </section>
            </section>
          </section>
        }

        @if (activeTab() === 'amenities') {
          <section class="hotel-section">
            <h4>Amenities & Media</h4>
            <section class="amenity-groups">
              <section>
                <h5>Internet</h5>
                <label class="hotel-check"><input type="checkbox" /> <span>Free Wi-Fi</span></label>
              </section>
              <section>
                <h5>Parking</h5>
                <label class="hotel-check"><input type="checkbox" /> <span>Free Parking</span></label>
                <label class="hotel-check"><input type="checkbox" /> <span>Valet Parking</span></label>
              </section>
              <section>
                <h5>Food & Beverage</h5>
                <label class="hotel-check"><input type="checkbox" /> <span>Restaurant</span></label>
                <label class="hotel-check"><input type="checkbox" /> <span>Room Service</span></label>
              </section>
              <section>
                <h5>Media</h5>
                <label class="amenity-field"><span>Hotel Logo</span><input class="amenity-input" type="file" disabled /></label>
                <label class="amenity-field"><span>Header Image</span><input class="amenity-input" type="file" disabled /></label>
              </section>
            </section>
          </section>
        }

        @if (activeTab() === 'buildings') {
          <section class="hotel-section">
            <h4>Building Master</h4>
            <section class="hotel-field-grid building-form-grid">
              <label class="amenity-field"><span>Hotel <b>*</b></span><input class="amenity-input" name="buildingHotel" [value]="currentHotelLabel()" disabled /></label>
              <label class="amenity-field"><span>Building Code <b>*</b></span><input class="amenity-input" name="buildingCode" maxlength="30" [(ngModel)]="buildingDraft.buildingCode" /></label>
              <label class="amenity-field"><span>Building / Wing Name <b>*</b></span><input class="amenity-input" name="buildingName" maxlength="150" [(ngModel)]="buildingDraft.buildingName" /></label>
              <label class="amenity-field wide"><span>Description</span><textarea class="amenity-input" name="buildingDescription" rows="3" [(ngModel)]="buildingDraft.description"></textarea></label>
              <label class="amenity-field"><span>Display Order</span><input class="amenity-input" type="number" min="0" name="buildingDisplayOrder" [(ngModel)]="buildingDraft.displayOrder" /></label>
              <label class="amenity-field"><span>Status <b>*</b></span><select class="amenity-select" name="buildingStatus" [(ngModel)]="buildingDraft.status"><option>Active</option><option>Inactive</option></select></label>
              <section class="building-form-actions">
                <button class="amenity-primary-button" type="button" (click)="saveBuilding()">{{ editingBuildingIndex === null ? 'Add Building' : 'Update Building' }}</button>
                @if (editingBuildingIndex !== null) {
                  <button class="amenity-secondary-button" type="button" (click)="cancelBuildingEdit()">Cancel</button>
                }
              </section>
            </section>

            @if (buildingMessage()) {
              <p class="hotel-message error">{{ buildingMessage() }}</p>
            }

          </section>
        }

        <footer class="hotel-form-actions">
          <button class="amenity-secondary-button" type="button" (click)="previousTab()">Previous</button>
          <button class="amenity-secondary-button" type="button" (click)="nextTab()">Next</button>
          <span></span>
          <button class="amenity-secondary-button" type="button" (click)="cancel()">Cancel</button>
          <button class="amenity-primary-button" type="submit" [disabled]="saving()">Save as Draft</button>
          <button class="amenity-primary-button" type="button" [disabled]="saving()" (click)="save('Activate')">Save & Activate</button>
        </footer>
      </form>
    </section>
  `,
})
export class HotelWizardComponent implements OnInit {
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly lookupsApi = inject(HotelLookupService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly tabs = [
    { key: 'basic', label: 'Basic Details' },
    { key: 'address', label: 'Address & Contact' },
    { key: 'operations', label: 'Operations & Policy' },
    { key: 'billing', label: 'Billing & Tax' },
    { key: 'sequences', label: 'Number Sequences' },
    { key: 'amenities', label: 'Amenities & Media' },
    { key: 'buildings', label: 'Buildings' },
  ];
  readonly activeTab = signal('basic');
  readonly saving = signal(false);
  readonly message = signal<string | null>(null);
  readonly messageType = signal<'info' | 'error'>('info');
  readonly propertyTypes = signal<HotelPropertyLookup[]>([]);
  readonly currencies = signal<HotelPropertyLookup[]>([]);
  readonly timeZones = signal<HotelPropertyLookup[]>([]);
  readonly paymentMethods = signal<HotelPropertyLookup[]>([]);
  readonly taxProfiles = signal<HotelPropertyLookup[]>([]);

  readonly statusOptions = HOTEL_PROPERTY_VALIDATION.statusOptions;
  readonly idProofOptions = HOTEL_PROPERTY_VALIDATION.idProofRequiredAtOptions;
  readonly resetOptions = HOTEL_PROPERTY_VALIDATION.resetFrequencyOptions;
  readonly currentYear = new Date().getFullYear();

  draft: CreateHotelWizardRequest = createDefaultHotelWizardRequest();
  buildingDraft: HotelBuildingRequest = this.emptyBuilding();
  editingBuildingIndex: number | null = null;
  hotelId: string | null = null;

  isEditMode() {
    return !!this.hotelId;
  }

  ngOnInit() {
    this.hotelId = this.route.snapshot.paramMap.get('id');
    forkJoin({
      propertyTypes: this.lookupsApi.getPropertyTypes(),
      currencies: this.lookupsApi.getCurrencies(),
      timeZones: this.lookupsApi.getTimeZones(),
      paymentMethods: this.lookupsApi.getPaymentMethods(),
      taxProfiles: this.lookupsApi.getTaxProfiles(),
    }).subscribe(result => {
      this.propertyTypes.set(result.propertyTypes);
      this.currencies.set(result.currencies);
      this.timeZones.set(result.timeZones);
      this.paymentMethods.set(result.paymentMethods);
      this.taxProfiles.set(result.taxProfiles);
      this.applyLookupDefaults();
    });

    if (this.hotelId) {
      this.hotelsApi.getHotel(this.hotelId).subscribe({
        next: value => {
          this.draft = this.withDefaults(value);
          this.applyLookupDefaults();
        },
        error: () => this.showMessage('Could not load hotel details.', 'error'),
      });
    } else {
      this.addTaxRegistration();
    }
  }

  save(mode: HotelSaveMode) {
    this.saving.set(true);
    this.message.set(null);
    const request = this.prepareRequest(mode);
    const saveRequest = this.hotelId
      ? this.hotelsApi.updateHotel(this.hotelId, request)
      : this.hotelsApi.createHotel(request);

    saveRequest.subscribe({
      next: () => {
        this.saving.set(false);
        this.router.navigate([this.hotelId ? '../../' : '../'], { relativeTo: this.route });
      },
      error: error => {
        this.saving.set(false);
        this.showMessage(error?.error?.message ?? 'Hotel save failed. Please verify required fields.', 'error');
      },
    });
  }

  cancel() {
    this.router.navigate([this.hotelId ? '../../' : '../'], { relativeTo: this.route });
  }

  addTaxRegistration() {
    this.draft.taxRegistrations.push({
      taxRegistrationType: 'GST',
      isDefault: this.draft.taxRegistrations.length === 0,
      status: 'Active',
    });
  }

  removeTaxRegistration(index: number) {
    this.draft.taxRegistrations.splice(index, 1);
  }

  currentHotelLabel() {
    return this.draft.hotel.hotelName?.trim() || this.draft.hotel.hotelCode?.trim() || 'Current hotel';
  }

  saveBuilding() {
    this.buildingMessage.set(null);
    const building = this.normalizedBuilding(this.buildingDraft);
    if (!building.buildingCode || !building.buildingName) {
      this.buildingMessage.set('Building code and building name are required.');
      return;
    }
    if (!HOTEL_PROPERTY_VALIDATION.hotelCodePattern.test(building.buildingCode)) {
      this.buildingMessage.set('Building code may contain uppercase letters, numbers, hyphen, and underscore only.');
      return;
    }
    const duplicate = this.draft.buildings.some((row, index) => index !== this.editingBuildingIndex && row.buildingCode.toUpperCase() === building.buildingCode);
    if (duplicate) {
      this.buildingMessage.set('Building code must be unique for this hotel.');
      return;
    }

    if (this.editingBuildingIndex === null) {
      this.draft.buildings.push(building);
    } else {
      this.draft.buildings[this.editingBuildingIndex] = { ...this.draft.buildings[this.editingBuildingIndex], ...building };
    }
    this.cancelBuildingEdit();
  }

  editBuilding(index: number) {
    this.editingBuildingIndex = index;
    this.buildingDraft = { ...this.draft.buildings[index] };
    this.buildingMessage.set(null);
  }

  removeBuilding(index: number) {
    const building = this.draft.buildings[index];
    if (!window.confirm(`Delete ${building.buildingName}?`)) return;
    this.draft.buildings.splice(index, 1);
    if (this.editingBuildingIndex === index) this.cancelBuildingEdit();
  }

  cancelBuildingEdit() {
    this.editingBuildingIndex = null;
    this.buildingDraft = this.emptyBuilding();
    this.buildingMessage.set(null);
  }

  nextTab() {
    const index = this.tabs.findIndex(tab => tab.key === this.activeTab());
    this.activeTab.set(this.tabs[Math.min(index + 1, this.tabs.length - 1)].key);
  }

  previousTab() {
    const index = this.tabs.findIndex(tab => tab.key === this.activeTab());
    this.activeTab.set(this.tabs[Math.max(index - 1, 0)].key);
  }

  preview(sequence: { prefix?: string; currentNumber: number; numberLength: number; resetFrequency: string; suffix?: string }) {
    const next = String((sequence.currentNumber ?? 0) + 1).padStart(sequence.numberLength || 6, '0');
    return sequence.resetFrequency === 'Yearly'
      ? `${sequence.prefix || ''}-${this.currentYear}-${next}${sequence.suffix || ''}`
      : `${sequence.prefix || ''}-${next}${sequence.suffix || ''}`;
  }

  private prepareRequest(mode: HotelSaveMode): CreateHotelWizardRequest {
    const request = this.withDefaults(this.draft);
    request.saveMode = mode;
    request.hotel.hotelCode = request.hotel.hotelCode?.trim().toUpperCase();
    request.hotel.status = mode === 'Activate' ? 'Active' : request.hotel.status;
    if (!request.bookingPolicy.childrenAllowed) request.bookingPolicy.childAgeLimit = undefined;
    if (!request.bookingPolicy.idProofRequired) request.bookingPolicy.idProofRequiredAt = 'CheckIn';
    if (!request.billingSettings.taxApplicable) request.billingSettings.defaultTaxProfileId = undefined;
    if (!request.billingSettings.advancePaymentRequired) request.billingSettings.defaultAdvancePercentage = undefined;
    request.taxRegistrations = request.taxRegistrations.filter(row => !!row.taxRegistrationNumber?.trim());
    request.buildings = request.buildings.map(row => this.normalizedBuilding(row));
    return request;
  }

  private withDefaults(value: CreateHotelWizardRequest): CreateHotelWizardRequest {
    const defaults = createDefaultHotelWizardRequest();
    return {
      ...defaults,
      ...value,
      hotel: { ...defaults.hotel, ...value.hotel },
      address: { ...defaults.address, ...value.address },
      contacts: { ...defaults.contacts, ...value.contacts },
      operationalSettings: { ...defaults.operationalSettings, ...value.operationalSettings },
      bookingPolicy: { ...defaults.bookingPolicy, ...value.bookingPolicy },
      billingSettings: { ...defaults.billingSettings, ...value.billingSettings },
      taxRegistrations: value.taxRegistrations?.length ? value.taxRegistrations : defaults.taxRegistrations,
      numberSequences: value.numberSequences?.length ? value.numberSequences : defaults.numberSequences,
      buildings: (value.buildings ?? []).map(row => this.normalizedBuilding(row)),
      amenityIds: value.amenityIds ?? [],
    };
  }

  private applyLookupDefaults() {
    if (!this.draft.hotel.propertyTypeId && this.propertyTypes()[0]) {
      this.draft.hotel.propertyTypeId = +this.propertyTypes()[0].id;
    }
    if (!this.draft.hotel.defaultCurrencyCode && this.currencies()[0]) {
      this.draft.hotel.defaultCurrencyCode = this.currencies()[0].code;
    }
    if (!this.draft.hotel.timeZoneCode && this.timeZones()[0]) {
      this.draft.hotel.timeZoneCode = this.timeZones()[0].code;
    }
    if (!this.draft.billingSettings.defaultPaymentMethodId && this.paymentMethods()[0]) {
      this.draft.billingSettings.defaultPaymentMethodId = +this.paymentMethods()[0].id;
    }
    if (this.draft.billingSettings.taxApplicable && !this.draft.billingSettings.defaultTaxProfileId && this.taxProfiles()[0]) {
      this.draft.billingSettings.defaultTaxProfileId = +this.taxProfiles()[0].id;
    }
  }

  private showMessage(message: string, type: 'info' | 'error') {
    this.message.set(message);
    this.messageType.set(type);
  }

  readonly buildingMessage = signal<string | null>(null);

  private emptyBuilding(): HotelBuildingRequest {
    return {
      buildingCode: '',
      buildingName: '',
      description: '',
      displayOrder: this.draft?.buildings?.length ?? 0,
      status: 'Active',
    };
  }

  private normalizedBuilding(building: HotelBuildingRequest): HotelBuildingRequest {
    return {
      ...building,
      buildingCode: building.buildingCode.trim().toUpperCase(),
      buildingName: building.buildingName.trim(),
      description: building.description?.trim() || undefined,
      displayOrder: Math.max(0, Number(building.displayOrder ?? 0)),
      status: building.status === 'Inactive' ? 'Inactive' : 'Active',
    };
  }
}
