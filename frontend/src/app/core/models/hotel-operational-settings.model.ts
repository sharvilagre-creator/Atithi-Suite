import type { PagedResult } from './api.model';

export type HotelOperationalSettingsStatus = 'Active' | 'Inactive';
export type CheckoutRoomStatus = 'Dirty' | 'Clean' | 'Inspection' | 'Maintenance';

export interface HotelOperationalSettingsListQuery {
  page?: number;
  size?: number;
  search?: string;
  hotelId?: string;
  status?: HotelOperationalSettingsStatus | '';
  sort?: string;
}

export interface HotelOperationalSettingsRow {
  id: string;
  hotelId: string;
  hotelCode: string;
  hotelName: string;
  defaultCheckInTime: string;
  defaultCheckoutTime: string;
  earlyCheckInAllowed: boolean;
  lateCheckoutAllowed: boolean;
  minimumBookingNights: number;
  maximumBookingNights?: number | null;
  advanceBookingDays?: number | null;
  sameDayBookingAllowed: boolean;
  autoRoomAssignment: boolean;
  overbookingAllowed: boolean;
  housekeepingRequiredBeforeCheckIn: boolean;
  defaultRoomStatusOnCheckout: string;
  status: HotelOperationalSettingsStatus | string;
  createdOnUtc?: string;
  modifiedOnUtc?: string | null;
}

export interface HotelOperationalSettingsRequest {
  hotelId: string;
  defaultCheckInTime: string;
  defaultCheckoutTime: string;
  earlyCheckInAllowed: boolean;
  lateCheckoutAllowed: boolean;
  minimumBookingNights: number;
  maximumBookingNights?: number | null;
  advanceBookingDays?: number | null;
  sameDayBookingAllowed: boolean;
  autoRoomAssignment: boolean;
  overbookingAllowed: boolean;
  housekeepingRequiredBeforeCheckIn: boolean;
  defaultRoomStatusOnCheckout: string;
  status: HotelOperationalSettingsStatus;
}

export type HotelOperationalSettingsPagedResult = PagedResult<HotelOperationalSettingsRow> & {
  size?: number;
};

export const HOTEL_OPERATIONAL_SETTINGS_STATUS_OPTIONS: HotelOperationalSettingsStatus[] = ['Active', 'Inactive'];
export const CHECKOUT_ROOM_STATUS_OPTIONS: CheckoutRoomStatus[] = ['Dirty', 'Clean', 'Inspection', 'Maintenance'];

export function createDefaultOperationalSettingsRequest(hotelId = ''): HotelOperationalSettingsRequest {
  return {
    hotelId,
    defaultCheckInTime: '14:00',
    defaultCheckoutTime: '11:00',
    earlyCheckInAllowed: false,
    lateCheckoutAllowed: false,
    minimumBookingNights: 1,
    maximumBookingNights: null,
    advanceBookingDays: null,
    sameDayBookingAllowed: true,
    autoRoomAssignment: true,
    overbookingAllowed: false,
    housekeepingRequiredBeforeCheckIn: true,
    defaultRoomStatusOnCheckout: 'Dirty',
    status: 'Active',
  };
}
