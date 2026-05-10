import type { PagedResult } from './api.model';

export interface HotelPropertyListQuery {
  page?: number;
  size?: number;
  search?: string;
  ownerId?: string;
  propertyTypeId?: number;
  city?: string;
  status?: string;
  isDefaultHotel?: boolean;
  starRating?: number;
  sort?: string;
}

export interface HotelPropertyListItem {
  hotelId: string;
  hotelCode: string;
  hotelName: string;
  propertyType?: string | null;
  starRating?: number | null;
  city?: string | null;
  primaryPhone?: string | null;
  primaryEmail?: string | null;
  defaultCurrencyCode: string;
  status: 'Draft' | 'Active' | 'Inactive' | 'Suspended' | string;
  isDefaultHotel: boolean;
  createdOnUtc: string;
}

export type HotelPropertyPagedResult = PagedResult<HotelPropertyListItem> & {
  size?: number;
};

export interface HotelPropertyLookup {
  id: string;
  code: string;
  name: string;
  status: string;
}

export type HotelSaveMode = 'Draft' | 'Activate' | 'AddRooms' | 'AddRoomTypes';

export interface CreateHotelWizardRequest {
  saveMode: HotelSaveMode;
  hotel: HotelBasicDetailsRequest;
  address: HotelAddressRequest;
  contacts: HotelSimplifiedContactsRequest;
  operationalSettings: HotelOperationalSettingsRequest;
  bookingPolicy: HotelBookingPolicyRequest;
  billingSettings: HotelBillingSettingsRequest;
  taxRegistrations: HotelTaxRegistrationRequest[];
  numberSequences: HotelNumberSequenceRequest[];
  buildings: HotelBuildingRequest[];
  amenityIds: number[];
}

export interface HotelBasicDetailsRequest {
  hotelCode?: string;
  hotelName: string;
  legalName?: string;
  propertyTypeId?: number;
  starRating?: number;
  establishedYear?: number;
  description?: string;
  defaultCurrencyCode: string;
  timeZoneCode: string;
  defaultLanguageCode: string;
  isDefaultHotel: boolean;
  displayOrder: number;
  status: string;
  remarks?: string;
}

export interface HotelAddressRequest {
  addressType: string;
  addressLine1?: string;
  addressLine2?: string;
  landmark?: string;
  city?: string;
  state?: string;
  country: string;
  postalCode?: string;
  latitude?: number;
  longitude?: number;
  mapUrl?: string;
  isPrimary: boolean;
  status: string;
}

export interface HotelSimplifiedContactsRequest {
  primaryPhone?: string;
  primaryEmail?: string;
  reservationEmail?: string;
  whatsAppNumber?: string;
  websiteUrl?: string;
  contactPersonName?: string;
}

export interface HotelOperationalSettingsRequest {
  defaultCheckInTime: string;
  defaultCheckoutTime: string;
  earlyCheckInAllowed: boolean;
  lateCheckoutAllowed: boolean;
  minimumBookingNights: number;
  maximumBookingNights?: number;
  advanceBookingDays?: number;
  sameDayBookingAllowed: boolean;
  autoRoomAssignment: boolean;
  overbookingAllowed: boolean;
  housekeepingRequiredBeforeCheckIn: boolean;
  defaultRoomStatusOnCheckout: string;
  status: string;
}

export interface HotelBookingPolicyRequest {
  idProofRequired: boolean;
  idProofRequiredAt: string;
  minimumGuestAge: number;
  childrenAllowed: boolean;
  childAgeLimit?: number;
  petsAllowed: boolean;
  smokingAllowed: boolean;
  unmarriedCouplesAllowed: boolean;
  localIdAllowed: boolean;
  defaultCancellationPolicyId?: number;
  defaultNoShowPolicyId?: number;
  termsAndConditions?: string;
  privacyPolicyText?: string;
  status: string;
}

export interface HotelBillingSettingsRequest {
  defaultPaymentMethodId?: number;
  taxApplicable: boolean;
  defaultTaxProfileId?: number;
  advancePaymentRequired: boolean;
  defaultAdvancePercentage?: number;
  allowPayAtHotel: boolean;
  allowOnlinePayment: boolean;
  allowPartialPayment: boolean;
  invoiceFooterText?: string;
  receiptFooterText?: string;
  status: string;
}

export interface HotelTaxRegistrationRequest {
  taxRegistrationType?: string;
  taxRegistrationNumber?: string;
  businessIdType?: string;
  businessIdNumber?: string;
  legalBillingName?: string;
  placeOfSupply?: string;
  stateCode?: string;
  effectiveFrom?: string;
  effectiveTo?: string;
  isDefault: boolean;
  status: string;
}

export interface HotelNumberSequenceRequest {
  sequenceType: string;
  prefix?: string;
  suffix?: string;
  startingNumber: number;
  currentNumber: number;
  numberLength: number;
  resetFrequency: string;
  lastResetDate?: string;
  status: string;
}

export interface HotelBuildingRequest {
  id?: number;
  buildingCode: string;
  buildingName: string;
  description?: string;
  displayOrder: number;
  status: string;
}

export interface CreateHotelWizardResponse {
  hotelId: string;
  hotelCode: string;
  status: string;
  recommendedNextStep: {
    label: string;
    route: string;
  };
}

export const HOTEL_PROPERTY_VALIDATION = {
  hotelCodePattern: /^[A-Z0-9_-]+$/,
  statusOptions: ['Draft', 'Active', 'Inactive', 'Suspended'],
  resetFrequencyOptions: ['Never', 'Yearly', 'Monthly', 'Daily'],
  idProofRequiredAtOptions: ['Booking', 'CheckIn', 'Both'],
};

export function createDefaultHotelWizardRequest(): CreateHotelWizardRequest {
  return {
    saveMode: 'Draft',
    hotel: {
      hotelName: '',
      defaultCurrencyCode: 'INR',
      timeZoneCode: 'Asia/Kolkata',
      defaultLanguageCode: 'en-IN',
      isDefaultHotel: false,
      displayOrder: 0,
      status: 'Draft',
    },
    address: {
      addressType: 'Physical',
      country: 'India',
      isPrimary: true,
      status: 'Active',
    },
    contacts: {},
    operationalSettings: {
      defaultCheckInTime: '14:00',
      defaultCheckoutTime: '11:00',
      earlyCheckInAllowed: false,
      lateCheckoutAllowed: false,
      minimumBookingNights: 1,
      maximumBookingNights: 30,
      advanceBookingDays: 365,
      sameDayBookingAllowed: true,
      autoRoomAssignment: true,
      overbookingAllowed: false,
      housekeepingRequiredBeforeCheckIn: true,
      defaultRoomStatusOnCheckout: 'Dirty',
      status: 'Active',
    },
    bookingPolicy: {
      idProofRequired: true,
      idProofRequiredAt: 'CheckIn',
      minimumGuestAge: 18,
      childrenAllowed: true,
      childAgeLimit: 12,
      petsAllowed: false,
      smokingAllowed: false,
      unmarriedCouplesAllowed: true,
      localIdAllowed: true,
      status: 'Active',
    },
    billingSettings: {
      taxApplicable: true,
      advancePaymentRequired: false,
      allowPayAtHotel: true,
      allowOnlinePayment: true,
      allowPartialPayment: false,
      status: 'Active',
    },
    taxRegistrations: [],
    numberSequences: [
      {
        sequenceType: 'Booking',
        prefix: 'BK',
        startingNumber: 1,
        currentNumber: 0,
        numberLength: 6,
        resetFrequency: 'Yearly',
        status: 'Active',
      },
      {
        sequenceType: 'Invoice',
        prefix: 'INV',
        startingNumber: 1,
        currentNumber: 0,
        numberLength: 6,
        resetFrequency: 'Yearly',
        status: 'Active',
      },
      {
        sequenceType: 'Receipt',
        prefix: 'RCT',
        startingNumber: 1,
        currentNumber: 0,
        numberLength: 6,
        resetFrequency: 'Yearly',
        status: 'Active',
      },
      {
        sequenceType: 'Refund',
        prefix: 'RF',
        startingNumber: 1,
        currentNumber: 0,
        numberLength: 6,
        resetFrequency: 'Yearly',
        status: 'Active',
      },
    ],
    buildings: [],
    amenityIds: [],
  };
}
