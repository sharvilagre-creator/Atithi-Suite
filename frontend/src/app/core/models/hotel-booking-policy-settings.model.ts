import type { PagedResult } from './api.model';

export type HotelBookingPolicySettingsStatus = 'Active' | 'Inactive';
export type IdProofRequiredAt = 'Booking' | 'CheckIn' | 'Both';

export interface HotelBookingPolicySettingsListQuery {
  page?: number;
  size?: number;
  search?: string;
  hotelId?: string;
  status?: HotelBookingPolicySettingsStatus | '';
  sort?: string;
}

export interface HotelBookingPolicySettingsRow {
  id: string;
  hotelId: string;
  hotelCode: string;
  hotelName: string;
  idProofRequired: boolean;
  idProofRequiredAt: IdProofRequiredAt | string;
  minimumGuestAge: number;
  childrenAllowed: boolean;
  childAgeLimit?: number | null;
  petsAllowed: boolean;
  smokingAllowed: boolean;
  unmarriedCouplesAllowed: boolean;
  localIdAllowed: boolean;
  defaultCancellationPolicyId?: number | null;
  defaultCancellationPolicyName?: string | null;
  defaultNoShowPolicyId?: number | null;
  defaultNoShowPolicyName?: string | null;
  termsAndConditions?: string | null;
  privacyPolicyText?: string | null;
  status: HotelBookingPolicySettingsStatus | string;
  createdOnUtc?: string;
  modifiedOnUtc?: string | null;
}

export interface HotelBookingPolicySettingsRequest {
  hotelId: string;
  idProofRequired: boolean;
  idProofRequiredAt: IdProofRequiredAt;
  minimumGuestAge: number;
  childrenAllowed: boolean;
  childAgeLimit?: number | null;
  petsAllowed: boolean;
  smokingAllowed: boolean;
  unmarriedCouplesAllowed: boolean;
  localIdAllowed: boolean;
  defaultCancellationPolicyId?: number | null;
  defaultNoShowPolicyId?: number | null;
  termsAndConditions?: string | null;
  privacyPolicyText?: string | null;
  status: HotelBookingPolicySettingsStatus;
}

export type HotelBookingPolicySettingsPagedResult = PagedResult<HotelBookingPolicySettingsRow> & {
  size?: number;
};

export const HOTEL_BOOKING_POLICY_STATUS_OPTIONS: HotelBookingPolicySettingsStatus[] = ['Active', 'Inactive'];
export const ID_PROOF_REQUIRED_AT_OPTIONS: IdProofRequiredAt[] = ['Booking', 'CheckIn', 'Both'];

export function createDefaultBookingPolicySettingsRequest(hotelId = ''): HotelBookingPolicySettingsRequest {
  return {
    hotelId,
    idProofRequired: true,
    idProofRequiredAt: 'CheckIn',
    minimumGuestAge: 18,
    childrenAllowed: true,
    childAgeLimit: 12,
    petsAllowed: false,
    smokingAllowed: false,
    unmarriedCouplesAllowed: true,
    localIdAllowed: true,
    defaultCancellationPolicyId: null,
    defaultNoShowPolicyId: null,
    termsAndConditions: null,
    privacyPolicyText: null,
    status: 'Active',
  };
}
