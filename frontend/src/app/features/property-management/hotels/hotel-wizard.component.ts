import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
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
import { AuthService } from '../../../core/auth/auth.service';
import { HotelLookupService } from '../../../core/services/hotel-lookup.service';
import { HotelPropertyService } from '../../../core/services/hotel-property.service';
import { TranslationService } from '../../../core/services/translation.service';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

@Component({
  selector: 'app-hotel-wizard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, TranslatePipe],
  styleUrl: './hotel-wizard.component.css',
  template: `
    <section class="amenity-panel hotel-form-panel">
      <header class="hotel-form-title">
        <h3>{{ isEditMode() ? ('hotelWizard.editHotel' | t) : ('hotelWizard.addHotel' | t) }}</h3>
        <a [routerLink]="isEditMode() ? '../../' : '../'" class="amenity-row-action">{{ 'hotelWizard.back' | t }}</a>
      </header>

      <nav class="hotel-form-tabs" [attr.aria-label]="'hotelWizard.tabsLabel' | t">
        @for (tab of tabs; track tab.key; let index = $index) {
          <button type="button" [class.active]="tab.key === activeTab()" (click)="activeTab.set(tab.key)">
            {{ index + 1 }}. {{ tab.labelKey | t }}
          </button>
        }
      </nav>

      @if (message()) {
        <p class="hotel-message" [class.error]="messageType() === 'error'">{{ message() }}</p>
      }

      <form class="hotel-form" #hotelForm="ngForm" (ngSubmit)="save('Draft')">
        @if (activeTab() === 'basic') {
          <section class="hotel-section">
            <h4>{{ 'hotelWizard.basicDetails' | t }}</h4>
            <section class="hotel-field-grid">
              <label class="amenity-field"><span>{{ 'hotelList.hotelCode' | t }} <b>*</b></span><input class="amenity-input" name="hotelCode" required maxlength="30" [disabled]="isEditMode() && !canManageLifecycle()" [(ngModel)]="draft.hotel.hotelCode" /></label>
              <label class="amenity-field"><span>{{ 'master.hotelName' | t }} <b>*</b></span><input class="amenity-input" name="hotelName" required maxlength="200" [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.hotelName" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.legalName' | t }}</span><input class="amenity-input" name="legalName" maxlength="250" [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.legalName" /></label>
              <label class="amenity-field"><span>{{ 'hotelList.propertyType' | t }} <b>*</b></span><select class="amenity-select" name="propertyTypeId" required [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.propertyTypeId"><option [ngValue]="undefined">{{ 'hotelWizard.select' | t }}</option>@for (item of propertyTypes(); track item.id) { <option [ngValue]="+item.id">{{ item.name }}</option> }</select></label>
              <label class="amenity-field"><span>{{ 'hotelList.starRating' | t }}</span><select class="amenity-select" name="starRating" [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.starRating"><option [ngValue]="undefined">{{ 'hotelWizard.select' | t }}</option>@for (rating of [1, 2, 3, 4, 5]; track rating) { <option [ngValue]="rating">{{ 'hotelWizard.star' | t: { count: rating } }}</option> }</select></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.establishedYear' | t }}</span><input class="amenity-input" type="number" name="establishedYear" min="1800" [max]="currentYear" [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.establishedYear" /></label>
              <label class="amenity-field"><span>{{ 'hotelList.defaultCurrency' | t }} <b>*</b></span><select class="amenity-select" name="defaultCurrencyCode" required [disabled]="isEditMode() && !canManageLifecycle()" [(ngModel)]="draft.hotel.defaultCurrencyCode">@for (item of currencies(); track item.id) { <option [ngValue]="item.code">{{ item.code }} - {{ item.name }}</option> }</select></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.timeZone' | t }} <b>*</b></span><select class="amenity-select" name="timeZoneCode" required [disabled]="isEditMode() && !canManageLifecycle()" [(ngModel)]="draft.hotel.timeZoneCode">@for (item of timeZones(); track item.id) { <option [ngValue]="item.code">{{ item.code }}</option> }</select></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.defaultLanguage' | t }} <b>*</b></span><select class="amenity-select" name="defaultLanguageCode" required [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.defaultLanguageCode"><option value="en-IN">{{ 'hotelWizard.language.en-IN' | t }}</option><option value="mr-IN">{{ 'hotelWizard.language.mr-IN' | t }}</option></select></label>
              <label class="amenity-field"><span>{{ 'common.status' | t }} <b>*</b></span><select class="amenity-select" name="status" required [disabled]="!canManageLifecycle()" [(ngModel)]="draft.hotel.status">@for (status of statusOptions; track status) { <option [value]="status">{{ hotelStatusTranslationKey(status) | t }}</option> }</select></label>
              <label class="hotel-check"><input type="checkbox" name="isDefaultHotel" [disabled]="!canManageLifecycle()" [(ngModel)]="draft.hotel.isDefaultHotel" /> <span>{{ 'hotelWizard.isDefaultHotel' | t }}</span></label>
            </section>
            <label class="amenity-field wide"><span>{{ 'common.description' | t }}</span><textarea class="amenity-input" name="description" rows="4" [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.description"></textarea></label>
            <label class="amenity-field wide"><span>{{ 'master.remarks' | t }}</span><textarea class="amenity-input" name="remarks" rows="3" [disabled]="!canEditStandard()" [(ngModel)]="draft.hotel.remarks"></textarea></label>
          </section>
        }

        @if (activeTab() === 'address') {
          <section class="hotel-section">
            <h4>{{ 'hotelWizard.addressContact' | t }}</h4>
            <fieldset class="hotel-field-grid" [disabled]="!canEditStandard()">
              <label class="amenity-field"><span>{{ 'hotelWizard.addressLine1' | t }} <b>*</b></span><input class="amenity-input" name="addressLine1" required maxlength="300" [(ngModel)]="draft.address.addressLine1" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.addressLine2' | t }}</span><input class="amenity-input" name="addressLine2" maxlength="300" [(ngModel)]="draft.address.addressLine2" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.landmark' | t }}</span><input class="amenity-input" name="landmark" maxlength="200" [(ngModel)]="draft.address.landmark" /></label>
              <label class="amenity-field"><span>{{ 'hotelList.city' | t }} <b>*</b></span><input class="amenity-input" name="city" required maxlength="100" [(ngModel)]="draft.address.city" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.state' | t }} <b>*</b></span><input class="amenity-input" name="state" required maxlength="100" [(ngModel)]="draft.address.state" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.country' | t }} <b>*</b></span><input class="amenity-input" name="country" required maxlength="100" [(ngModel)]="draft.address.country" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.postalCode' | t }} <b>*</b></span><input class="amenity-input" name="postalCode" required maxlength="20" [(ngModel)]="draft.address.postalCode" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.latitude' | t }}</span><input class="amenity-input" type="number" name="latitude" min="-90" max="90" [(ngModel)]="draft.address.latitude" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.longitude' | t }}</span><input class="amenity-input" type="number" name="longitude" min="-180" max="180" [(ngModel)]="draft.address.longitude" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.mapUrl' | t }}</span><input class="amenity-input" name="mapUrl" maxlength="1000" [(ngModel)]="draft.address.mapUrl" /></label>
              <label class="amenity-field"><span>{{ 'hotelList.primaryPhone' | t }} <b>*</b></span><input class="amenity-input" name="primaryPhone" required maxlength="30" [(ngModel)]="draft.contacts.primaryPhone" /></label>
              <label class="amenity-field"><span>{{ 'hotelList.primaryEmail' | t }} <b>*</b></span><input class="amenity-input" type="email" name="primaryEmail" required maxlength="254" [(ngModel)]="draft.contacts.primaryEmail" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.reservationEmail' | t }}</span><input class="amenity-input" type="email" name="reservationEmail" maxlength="254" [(ngModel)]="draft.contacts.reservationEmail" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.whatsAppNumber' | t }}</span><input class="amenity-input" name="whatsAppNumber" maxlength="30" [(ngModel)]="draft.contacts.whatsAppNumber" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.websiteUrl' | t }}</span><input class="amenity-input" type="url" name="websiteUrl" [(ngModel)]="draft.contacts.websiteUrl" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.contactPersonName' | t }}</span><input class="amenity-input" name="contactPersonName" maxlength="150" [(ngModel)]="draft.contacts.contactPersonName" /></label>
            </fieldset>
          </section>
        }

        @if (activeTab() === 'operations') {
          <section class="hotel-section">
            <h4>{{ 'hotelWizard.operationalSettings' | t }}</h4>
            <fieldset class="hotel-field-grid" [disabled]="!canEditOperations()">
              <label class="amenity-field"><span>{{ 'hotelSettings.defaultCheckInTime' | t }} <b>*</b></span><input class="amenity-input" type="time" name="defaultCheckInTime" required [(ngModel)]="draft.operationalSettings.defaultCheckInTime" /></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.defaultCheckoutTime' | t }} <b>*</b></span><input class="amenity-input" type="time" name="defaultCheckoutTime" required [(ngModel)]="draft.operationalSettings.defaultCheckoutTime" /></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.minimumBookingNights' | t }} <b>*</b></span><input class="amenity-input" type="number" name="minimumBookingNights" min="1" required [(ngModel)]="draft.operationalSettings.minimumBookingNights" /></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.maximumBookingNights' | t }}</span><input class="amenity-input" type="number" name="maximumBookingNights" min="1" [(ngModel)]="draft.operationalSettings.maximumBookingNights" /></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.defaultCheckoutRoomStatus' | t }} <b>*</b></span><select class="amenity-select" name="defaultRoomStatusOnCheckout" required [(ngModel)]="draft.operationalSettings.defaultRoomStatusOnCheckout">@for (status of checkoutRoomStatusOptions; track status) { <option [value]="status">{{ checkoutRoomStatusTranslationKey(status) | t }}</option> }</select></label>
              <label class="hotel-check"><input type="checkbox" name="sameDayBookingAllowed" [(ngModel)]="draft.operationalSettings.sameDayBookingAllowed" /> <span>{{ 'hotelSettings.sameDayBookingAllowed' | t }}</span></label>
              <label class="hotel-check"><input type="checkbox" name="autoRoomAssignment" [(ngModel)]="draft.operationalSettings.autoRoomAssignment" /> <span>{{ 'hotelSettings.autoRoomAssignment' | t }}</span></label>
              <label class="hotel-check"><input type="checkbox" name="overbookingAllowed" [disabled]="!canManageLifecycle()" [(ngModel)]="draft.operationalSettings.overbookingAllowed" /> <span>{{ 'hotelSettings.overbookingAllowed' | t }}</span></label>
              <label class="hotel-check"><input type="checkbox" name="housekeepingRequiredBeforeCheckIn" [(ngModel)]="draft.operationalSettings.housekeepingRequiredBeforeCheckIn" /> <span>{{ 'hotelSettings.housekeepingRequiredBeforeCheckIn' | t }}</span></label>
            </fieldset>

            <h4>{{ 'hotelWizard.bookingPolicy' | t }}</h4>
            <fieldset class="hotel-field-grid" [disabled]="!canEditPolicy()">
              <label class="hotel-check"><input type="checkbox" name="idProofRequired" [(ngModel)]="draft.bookingPolicy.idProofRequired" /> <span>{{ 'hotelSettings.idProofRequired' | t }} *</span></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.idProofRequiredAt' | t }} <b>*</b></span><select class="amenity-select" name="idProofRequiredAt" [disabled]="!draft.bookingPolicy.idProofRequired" [(ngModel)]="draft.bookingPolicy.idProofRequiredAt">@for (option of idProofOptions; track option) { <option [value]="option">{{ idProofTranslationKey(option) | t }}</option> }</select></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.minimumGuestAge' | t }} <b>*</b></span><input class="amenity-input" type="number" name="minimumGuestAge" min="0" required [(ngModel)]="draft.bookingPolicy.minimumGuestAge" /></label>
              <label class="hotel-check"><input type="checkbox" name="childrenAllowed" [(ngModel)]="draft.bookingPolicy.childrenAllowed" /> <span>{{ 'hotelSettings.childrenAllowed' | t }}</span></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.childAgeLimit' | t }}</span><input class="amenity-input" type="number" name="childAgeLimit" min="0" [disabled]="!draft.bookingPolicy.childrenAllowed" [(ngModel)]="draft.bookingPolicy.childAgeLimit" /></label>
              <label class="hotel-check"><input type="checkbox" name="petsAllowed" [(ngModel)]="draft.bookingPolicy.petsAllowed" /> <span>{{ 'hotelSettings.petsAllowed' | t }}</span></label>
              <label class="hotel-check"><input type="checkbox" name="smokingAllowed" [(ngModel)]="draft.bookingPolicy.smokingAllowed" /> <span>{{ 'hotelSettings.smokingAllowed' | t }}</span></label>
              <label class="hotel-check"><input type="checkbox" name="unmarriedCouplesAllowed" [(ngModel)]="draft.bookingPolicy.unmarriedCouplesAllowed" /> <span>{{ 'hotelSettings.unmarriedCouplesAllowed' | t }}</span></label>
              <label class="hotel-check"><input type="checkbox" name="localIdAllowed" [(ngModel)]="draft.bookingPolicy.localIdAllowed" /> <span>{{ 'hotelSettings.localIdAllowed' | t }}</span></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.defaultCancellationPolicy' | t }}</span><select class="amenity-select" name="defaultCancellationPolicyId" [disabled]="!canManageLifecycle()" [(ngModel)]="draft.bookingPolicy.defaultCancellationPolicyId"><option [ngValue]="undefined">{{ 'master.value.none' | t }}</option></select></label>
              <label class="amenity-field"><span>{{ 'hotelSettings.defaultNoShowPolicy' | t }}</span><select class="amenity-select" name="defaultNoShowPolicyId" [disabled]="!canManageLifecycle()" [(ngModel)]="draft.bookingPolicy.defaultNoShowPolicyId"><option [ngValue]="undefined">{{ 'master.value.none' | t }}</option></select></label>
            </fieldset>
            <label class="amenity-field wide"><span>{{ 'hotelSettings.termsAndConditions' | t }}</span><textarea class="amenity-input" name="termsAndConditions" rows="4" [disabled]="!canEditPolicy()" [(ngModel)]="draft.bookingPolicy.termsAndConditions"></textarea></label>
            <label class="amenity-field wide"><span>{{ 'hotelSettings.privacyPolicyText' | t }}</span><textarea class="amenity-input" name="privacyPolicyText" rows="4" [disabled]="!canEditPolicy()" [(ngModel)]="draft.bookingPolicy.privacyPolicyText"></textarea></label>
          </section>
        }

        @if (activeTab() === 'billing') {
          <section class="hotel-section">
            <h4>{{ 'hotelWizard.billingSettings' | t }}</h4>
            <fieldset class="hotel-field-grid" [disabled]="!canEditBilling()">
              <label class="amenity-field"><span>{{ 'hotelWizard.defaultPaymentMethod' | t }}</span><select class="amenity-select" name="defaultPaymentMethodId" [(ngModel)]="draft.billingSettings.defaultPaymentMethodId"><option [ngValue]="undefined">{{ 'hotelWizard.select' | t }}</option>@for (item of paymentMethods(); track item.id) { <option [ngValue]="+item.id">{{ item.name }}</option> }</select></label>
              <label class="hotel-check"><input type="checkbox" name="taxApplicable" [(ngModel)]="draft.billingSettings.taxApplicable" /> <span>{{ 'hotelWizard.taxApplicable' | t }} *</span></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.defaultTaxProfile' | t }}</span><select class="amenity-select" name="defaultTaxProfileId" [disabled]="!draft.billingSettings.taxApplicable" [(ngModel)]="draft.billingSettings.defaultTaxProfileId"><option [ngValue]="undefined">{{ 'hotelWizard.select' | t }}</option>@for (item of taxProfiles(); track item.id) { <option [ngValue]="+item.id">{{ item.name }}</option> }</select></label>
              <label class="hotel-check"><input type="checkbox" name="advancePaymentRequired" [(ngModel)]="draft.billingSettings.advancePaymentRequired" /> <span>{{ 'hotelWizard.advancePaymentRequired' | t }} *</span></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.defaultAdvancePercentage' | t }}</span><input class="amenity-input" type="number" name="defaultAdvancePercentage" min="0" max="100" [disabled]="!draft.billingSettings.advancePaymentRequired" [(ngModel)]="draft.billingSettings.defaultAdvancePercentage" /></label>
              <label class="hotel-check"><input type="checkbox" name="allowPayAtHotel" [(ngModel)]="draft.billingSettings.allowPayAtHotel" /> <span>{{ 'hotelWizard.allowPayAtHotel' | t }} *</span></label>
              <label class="hotel-check"><input type="checkbox" name="allowOnlinePayment" [(ngModel)]="draft.billingSettings.allowOnlinePayment" /> <span>{{ 'hotelWizard.allowOnlinePayment' | t }} *</span></label>
              <label class="hotel-check"><input type="checkbox" name="allowPartialPayment" [(ngModel)]="draft.billingSettings.allowPartialPayment" /> <span>{{ 'hotelWizard.allowPartialPayment' | t }} *</span></label>
              <label class="amenity-field"><span>{{ 'common.status' | t }}</span><select class="amenity-select" name="billingStatus" [(ngModel)]="draft.billingSettings.status"><option value="Active">{{ 'master.value.active' | t }}</option><option value="Inactive">{{ 'master.value.inactive' | t }}</option></select></label>
            </fieldset>
            <label class="amenity-field wide"><span>{{ 'hotelWizard.invoiceFooterText' | t }}</span><textarea class="amenity-input" name="invoiceFooterText" rows="3" [disabled]="!canEditBilling()" [(ngModel)]="draft.billingSettings.invoiceFooterText"></textarea></label>
            <label class="amenity-field wide"><span>{{ 'hotelWizard.receiptFooterText' | t }}</span><textarea class="amenity-input" name="receiptFooterText" rows="3" [disabled]="!canEditBilling()" [(ngModel)]="draft.billingSettings.receiptFooterText"></textarea></label>

            <h4>{{ 'hotelWizard.taxRegistration' | t }}</h4>
            <section class="tax-actions"><button class="amenity-primary-button" type="button" [disabled]="!canEditBilling()" (click)="addTaxRegistration()">{{ 'hotelWizard.addTaxRegistration' | t }}</button></section>
            @for (tax of draft.taxRegistrations; track $index; let index = $index) {
              <fieldset class="hotel-field-grid tax-card" [disabled]="!canEditBilling()">
                <label class="amenity-field"><span>{{ 'hotelWizard.taxRegistrationType' | t }} <b>*</b></span><select class="amenity-select" [name]="'taxType' + index" [(ngModel)]="tax.taxRegistrationType"><option>GST</option><option>VAT</option><option>SalesTax</option><option>TourismTax</option><option>ServiceTax</option><option>PAN</option><option>FSSAI</option><option>TradeLicense</option></select></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.taxRegistrationNumber' | t }} <b>*</b></span><input class="amenity-input" [name]="'taxNo' + index" [(ngModel)]="tax.taxRegistrationNumber" /></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.businessIdType' | t }}</span><select class="amenity-select" [name]="'businessType' + index" [(ngModel)]="tax.businessIdType"><option [ngValue]="undefined">{{ 'hotelWizard.select' | t }}</option><option>PAN</option><option>FSSAI</option><option>TradeLicense</option></select></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.businessIdNumber' | t }}</span><input class="amenity-input" [name]="'businessNo' + index" [(ngModel)]="tax.businessIdNumber" /></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.legalBillingName' | t }}</span><input class="amenity-input" [name]="'legalBillingName' + index" [(ngModel)]="tax.legalBillingName" /></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.placeOfSupply' | t }}</span><input class="amenity-input" [name]="'placeOfSupply' + index" [(ngModel)]="tax.placeOfSupply" /></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.stateCode' | t }}</span><input class="amenity-input" [name]="'stateCode' + index" [(ngModel)]="tax.stateCode" /></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.effectiveFrom' | t }}</span><input class="amenity-input" type="date" [name]="'effectiveFrom' + index" [(ngModel)]="tax.effectiveFrom" /></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.effectiveTo' | t }}</span><input class="amenity-input" type="date" [name]="'effectiveTo' + index" [(ngModel)]="tax.effectiveTo" /></label>
                <label class="hotel-check"><input type="checkbox" [name]="'taxDefault' + index" [(ngModel)]="tax.isDefault" /> <span>{{ 'hotelWizard.isDefault' | t }}</span></label>
                <label class="amenity-field"><span>{{ 'common.status' | t }}</span><select class="amenity-select" [name]="'taxStatus' + index" [(ngModel)]="tax.status"><option value="Active">{{ 'master.value.active' | t }}</option><option value="Inactive">{{ 'master.value.inactive' | t }}</option></select></label>
                <button class="amenity-row-action warn" type="button" [disabled]="!canEditBilling()" (click)="removeTaxRegistration(index)">{{ 'hotelWizard.remove' | t }}</button>
              </fieldset>
            }
          </section>
        }

        @if (activeTab() === 'sequences') {
          <section class="hotel-section">
            <h4>{{ 'hotelWizard.numberSequences' | t }}</h4>
            <section class="amenity-table-wrap">
              <section class="amenity-table-scroll">
                <table class="amenity-grid hotel-sequence-grid">
                  <thead><tr><th>{{ 'hotelWizard.sequenceType' | t }}</th><th>{{ 'hotelWizard.prefix' | t }}</th><th>{{ 'hotelWizard.currentNo' | t }}</th><th>{{ 'hotelWizard.length' | t }}</th><th>{{ 'hotelWizard.reset' | t }}</th><th>{{ 'hotelWizard.preview' | t }}</th></tr></thead>
                  <tbody>
                    @for (sequence of draft.numberSequences; track sequence.sequenceType) {
                      <tr>
                        <td>{{ sequence.sequenceType }}</td>
                        <td><input class="amenity-input compact" [name]="sequence.sequenceType + 'Prefix'" [disabled]="!canManageSequences()" [(ngModel)]="sequence.prefix" /></td>
                        <td><input class="amenity-input compact" type="number" min="0" [name]="sequence.sequenceType + 'Current'" [disabled]="!canManageSequences()" [(ngModel)]="sequence.currentNumber" /></td>
                        <td><input class="amenity-input compact" type="number" min="3" max="10" [name]="sequence.sequenceType + 'Length'" [disabled]="!canManageSequences()" [(ngModel)]="sequence.numberLength" /></td>
                        <td><select class="amenity-select compact" [name]="sequence.sequenceType + 'Reset'" [disabled]="!canManageSequences()" [(ngModel)]="sequence.resetFrequency">@for (option of resetOptions; track option) { <option [value]="option">{{ resetFrequencyTranslationKey(option) | t }}</option> }</select></td>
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
            <h4>{{ 'hotelWizard.amenitiesMedia' | t }}</h4>
            <section class="amenity-groups">
              <section>
                <h5>{{ 'hotelWizard.internet' | t }}</h5>
                <label class="hotel-check"><input type="checkbox" [disabled]="!canEditMedia()" /> <span>{{ 'hotelWizard.freeWifi' | t }}</span></label>
              </section>
              <section>
                <h5>{{ 'hotelWizard.parking' | t }}</h5>
                <label class="hotel-check"><input type="checkbox" [disabled]="!canEditMedia()" /> <span>{{ 'hotelWizard.freeParking' | t }}</span></label>
                <label class="hotel-check"><input type="checkbox" [disabled]="!canEditMedia()" /> <span>{{ 'hotelWizard.valetParking' | t }}</span></label>
              </section>
              <section>
                <h5>{{ 'hotelWizard.foodBeverage' | t }}</h5>
                <label class="hotel-check"><input type="checkbox" [disabled]="!canEditMedia()" /> <span>{{ 'hotelWizard.restaurant' | t }}</span></label>
                <label class="hotel-check"><input type="checkbox" [disabled]="!canEditMedia()" /> <span>{{ 'hotelWizard.roomService' | t }}</span></label>
              </section>
              <section>
                <h5>{{ 'hotelWizard.media' | t }}</h5>
                <label class="amenity-field"><span>{{ 'hotelWizard.hotelLogo' | t }}</span><input class="amenity-input" type="file" disabled /></label>
                <label class="amenity-field"><span>{{ 'hotelWizard.headerImage' | t }}</span><input class="amenity-input" type="file" disabled /></label>
              </section>
            </section>
          </section>
        }

        @if (activeTab() === 'buildings') {
          <section class="hotel-section">
            <h4>{{ 'hotelWizard.buildingMaster' | t }}</h4>
            <section class="hotel-field-grid building-form-grid">
              <label class="amenity-field"><span>{{ 'master.hotel' | t }} <b>*</b></span><input class="amenity-input" name="buildingHotel" [value]="currentHotelLabel()" disabled /></label>
              <label class="amenity-field"><span>{{ 'propertySetup.buildingCode' | t }} <b>*</b></span><input class="amenity-input" name="buildingCode" maxlength="30" [disabled]="!canManageStructure() || (editingBuildingIndex !== null && !canManageLifecycle())" [(ngModel)]="buildingDraft.buildingCode" /></label>
              <label class="amenity-field"><span>{{ 'hotelWizard.buildingWingName' | t }} <b>*</b></span><input class="amenity-input" name="buildingName" maxlength="150" [disabled]="!canManageStructure()" [(ngModel)]="buildingDraft.buildingName" /></label>
              <label class="amenity-field wide"><span>{{ 'common.description' | t }}</span><textarea class="amenity-input" name="buildingDescription" rows="3" [disabled]="!canManageStructure()" [(ngModel)]="buildingDraft.description"></textarea></label>
              <label class="amenity-field"><span>{{ 'common.displayOrder' | t }}</span><input class="amenity-input" type="number" min="0" name="buildingDisplayOrder" [disabled]="!canManageStructure()" [(ngModel)]="buildingDraft.displayOrder" /></label>
              <label class="amenity-field"><span>{{ 'common.status' | t }} <b>*</b></span><select class="amenity-select" name="buildingStatus" [disabled]="!canManageLifecycle()" [(ngModel)]="buildingDraft.status"><option value="Active">{{ 'master.value.active' | t }}</option><option value="Inactive">{{ 'master.value.inactive' | t }}</option></select></label>
              <section class="building-form-actions">
                <button class="amenity-primary-button" type="button" [disabled]="!canManageStructure()" (click)="saveBuilding()">{{ editingBuildingIndex === null ? ('propertySetup.addBuilding' | t) : ('hotelWizard.updateBuilding' | t) }}</button>
                @if (editingBuildingIndex !== null) {
                  <button class="amenity-secondary-button" type="button" (click)="cancelBuildingEdit()">{{ 'common.cancel' | t }}</button>
                }
              </section>
            </section>

            @if (buildingMessage()) {
              <p class="hotel-message error">{{ buildingMessage() }}</p>
            }

          </section>
        }

        <footer class="hotel-form-actions">
          <button class="amenity-secondary-button" type="button" (click)="previousTab()">{{ 'hotelWizard.previous' | t }}</button>
          <button class="amenity-secondary-button" type="button" (click)="nextTab()">{{ 'common.next' | t }}</button>
          <span></span>
          <button class="amenity-secondary-button" type="button" (click)="cancel()">{{ 'common.cancel' | t }}</button>
          <button class="amenity-primary-button" type="submit" [disabled]="saving() || !canSave('Draft')">{{ 'hotelWizard.saveAsDraft' | t }}</button>
          @if (canManageLifecycle()) {
            <button class="amenity-primary-button" type="button" [disabled]="saving() || !canSave('Activate')" (click)="save('Activate')">{{ 'hotelWizard.saveAndActivate' | t }}</button>
          }
        </footer>
      </form>
    </section>
  `,
})
export class HotelWizardComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly hotelsApi = inject(HotelPropertyService);
  private readonly lookupsApi = inject(HotelLookupService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly translations = inject(TranslationService);

  readonly tabs = [
    { key: 'basic', labelKey: 'hotelWizard.tab.basic' },
    { key: 'address', labelKey: 'hotelWizard.tab.address' },
    { key: 'operations', labelKey: 'hotelWizard.tab.operations' },
    { key: 'billing', labelKey: 'hotelWizard.tab.billing' },
    { key: 'sequences', labelKey: 'hotelWizard.tab.sequences' },
    { key: 'amenities', labelKey: 'hotelWizard.tab.amenities' },
    { key: 'buildings', labelKey: 'hotelWizard.tab.buildings' },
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
  readonly canCreateHotel = computed(() => this.auth.hasPermission('hotel.create'));
  readonly canEditStandard = computed(() => this.auth.hasPermission('hotel.standard.edit'));
  readonly canEditOperations = computed(() => this.auth.hasPermission('hotel.operations.edit'));
  readonly canEditPolicy = computed(() => this.auth.hasPermission('hotel.policy.edit'));
  readonly canEditBilling = computed(() => this.auth.hasPermission('hotel.billing.edit'));
  readonly canManageSequences = computed(() => this.auth.hasPermission('hotel.sequence.manage'));
  readonly canEditMedia = computed(() => this.auth.hasPermission('hotel.media.edit'));
  readonly canManageStructure = computed(() => this.auth.hasPermission('hotel.structure.manage'));
  readonly canManageLifecycle = computed(() => this.auth.hasPermission('hotel.lifecycle.manage'));
  readonly canEditAnySection = computed(() =>
    this.canEditStandard() ||
    this.canEditOperations() ||
    this.canEditPolicy() ||
    this.canEditBilling() ||
    this.canManageSequences() ||
    this.canEditMedia() ||
    this.canManageStructure());

  readonly statusOptions = HOTEL_PROPERTY_VALIDATION.statusOptions;
  readonly idProofOptions = HOTEL_PROPERTY_VALIDATION.idProofRequiredAtOptions;
  readonly resetOptions = HOTEL_PROPERTY_VALIDATION.resetFrequencyOptions;
  readonly checkoutRoomStatusOptions = ['Dirty', 'Clean', 'Inspection', 'Maintenance'];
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
    if (!this.hotelId && !this.canCreateHotel()) {
      this.showMessage(this.t('hotelWizard.hotelSaveFailed', 'Hotel save failed. Please verify required fields.'), 'error');
    }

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
        error: () => this.showMessage(this.t('hotelWizard.hotelLoadFailed', 'Could not load hotel details.'), 'error'),
      });
    } else {
      this.addTaxRegistration();
    }
  }

  save(mode: HotelSaveMode) {
    if (!this.canSave(mode)) {
      this.showMessage(this.t('hotelWizard.hotelSaveFailed', 'Hotel save failed. Please verify required fields.'), 'error');
      return;
    }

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
        this.showMessage(error?.error?.message ?? this.t('hotelWizard.hotelSaveFailed', 'Hotel save failed. Please verify required fields.'), 'error');
      },
    });
  }

  canSave(mode: HotelSaveMode) {
    if (!this.isEditMode()) return this.canCreateHotel();
    if (mode === 'Activate' && !this.canManageLifecycle()) return false;
    return this.canEditAnySection();
  }

  cancel() {
    this.router.navigate([this.hotelId ? '../../' : '../'], { relativeTo: this.route });
  }

  addTaxRegistration() {
    if (!this.canEditBilling()) return;
    this.draft.taxRegistrations.push({
      taxRegistrationType: 'GST',
      isDefault: this.draft.taxRegistrations.length === 0,
      status: 'Active',
    });
  }

  removeTaxRegistration(index: number) {
    if (!this.canEditBilling()) return;
    this.draft.taxRegistrations.splice(index, 1);
  }

  currentHotelLabel() {
    return this.draft.hotel.hotelName?.trim() || this.draft.hotel.hotelCode?.trim() || this.t('hotelWizard.currentHotel', 'Current hotel');
  }

  saveBuilding() {
    if (!this.canManageStructure()) return;

    this.buildingMessage.set(null);
    let building = this.normalizedBuilding(this.buildingDraft);
    if (this.editingBuildingIndex !== null && !this.canManageLifecycle()) {
      const existing = this.draft.buildings[this.editingBuildingIndex];
      building = { ...building, buildingCode: existing.buildingCode, status: existing.status };
    }

    if (!building.buildingCode || !building.buildingName) {
      this.buildingMessage.set(this.t('propertySetup.buildingRequired', 'Building code and building name are required.'));
      return;
    }
    if (!HOTEL_PROPERTY_VALIDATION.hotelCodePattern.test(building.buildingCode)) {
      this.buildingMessage.set(this.t('propertySetup.buildingCodePattern', 'Building code may contain uppercase letters, numbers, hyphen, and underscore only.'));
      return;
    }
    const duplicate = this.draft.buildings.some((row, index) => index !== this.editingBuildingIndex && row.buildingCode.toUpperCase() === building.buildingCode);
    if (duplicate) {
      this.buildingMessage.set(this.t('propertySetup.buildingCodeUnique', 'Building code must be unique for this hotel.'));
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
    if (!this.canManageStructure()) return;
    this.editingBuildingIndex = index;
    this.buildingDraft = { ...this.draft.buildings[index] };
    this.buildingMessage.set(null);
  }

  removeBuilding(index: number) {
    if (!this.canManageLifecycle()) return;
    const building = this.draft.buildings[index];
    if (!window.confirm(this.t('common.deleteConfirm', 'Delete {name}?', { name: building.buildingName }))) return;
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

  hotelStatusTranslationKey(status: string) {
    if (status === 'Draft') return 'hotelList.status.draft';
    if (status === 'Suspended') return 'hotelList.status.suspended';
    return status === 'Inactive' ? 'master.value.inactive' : 'master.value.active';
  }

  checkoutRoomStatusTranslationKey(status: string) {
    return `hotelSettings.checkoutRoomStatus.${status}`;
  }

  idProofTranslationKey(option: string) {
    return `hotelSettings.idProofAt.${option}`;
  }

  resetFrequencyTranslationKey(option: string) {
    return `hotelWizard.resetFrequency.${option}`;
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

  private t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }
}
