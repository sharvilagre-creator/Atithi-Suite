import type { RateInventoryLookup } from './rate-inventory.model';

export type AvailabilityLookup = RateInventoryLookup;

export interface AvailabilitySearchRequest {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children?: number;
  rooms: number;
  roomTypeId?: string | null;
  ratePlanId?: string | null;
  promoCode?: string | null;
}

export interface AvailabilitySearchResponse {
  hotelId: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  roomsRequested: number;
  adults: number;
  children: number;
  currencyCode: string;
  promo?: PromoEvaluationSummary | null;
  items: AvailabilitySearchResult[];
  message: string;
}

export interface AvailabilitySearchResult {
  optionId: string;
  hotelId: string;
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId: string;
  ratePlanName: string;
  availableRooms: number;
  baseRate: number;
  tax: number;
  discount: number;
  totalAmount: number;
  currencyCode: string;
  cancellationPolicy?: CancellationPolicySummary | null;
  promo?: PromoEvaluationSummary | null;
  nightlyBreakdown: NightlyAvailabilityPrice[];
  selection: AvailabilitySelectionPayload;
}

export interface NightlyAvailabilityPrice {
  date: string;
  availableRooms: number;
  baseRate: number;
  taxProfileId?: number | null;
  tax: number;
}

export interface CancellationPolicySummary {
  id: number;
  name: string;
  summary: string;
  refundAllowed: boolean;
}

export interface PromoEvaluationSummary {
  code: string;
  applied: boolean;
  discountType?: string | null;
  discountValue?: number | null;
  discountAmount: number;
  message: string;
}

export interface AvailabilitySelectionPayload {
  optionId: string;
  hotelId: string;
  roomTypeId: string;
  ratePlanId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children: number;
  rooms: number;
  baseRate: number;
  tax: number;
  discount: number;
  totalAmount: number;
  currencyCode: string;
  promoCode?: string | null;
}
