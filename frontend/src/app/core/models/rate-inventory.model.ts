import type { PagedResult } from './room-setup.model';

export interface RateInventoryListQuery {
  page: number;
  size: number;
  sort?: string;
  search?: string;
  status?: string;
  hotelId?: string;
  roomTypeId?: string;
  ratePlanId?: string;
  fromDate?: string;
  toDate?: string;
  stopSell?: boolean;
}

export type RateInventoryPagedResult<T> = PagedResult<T>;

export interface RateInventoryLookup {
  id: string;
  code: string;
  name: string;
  status: string;
  parentId?: string | null;
  bedTypeName?: string | null;
}

export interface MealPlan {
  id: number;
  mealPlanCode: string;
  mealPlanName: string;
  description?: string | null;
  displayOrder: number;
  status: string;
}

export interface UpsertMealPlanRequest {
  mealPlanCode: string;
  mealPlanName: string;
  description?: string | null;
  displayOrder: number;
  status?: string | null;
}

export interface CancellationPolicy {
  id: number;
  policyCode: string;
  policyName: string;
  policyType: string;
  description?: string | null;
  freeCancellationBeforeHours: number;
  cancellationChargeType: string;
  cancellationChargeValue: number;
  noShowChargeType: string;
  noShowChargeValue: number;
  refundAllowed: boolean;
  displayOrder: number;
  status: string;
}

export interface UpsertCancellationPolicyRequest {
  policyCode: string;
  policyName: string;
  policyType: string;
  description?: string | null;
  freeCancellationBeforeHours: number;
  cancellationChargeType: string;
  cancellationChargeValue: number;
  noShowChargeType: string;
  noShowChargeValue: number;
  refundAllowed: boolean;
  displayOrder: number;
  status?: string | null;
}

export interface RatePlan {
  id: string;
  hotelId: string;
  hotelName: string;
  ratePlanCode: string;
  ratePlanName: string;
  mealPlanId?: number | null;
  mealPlanName?: string | null;
  cancellationPolicyId?: number | null;
  cancellationPolicyName?: string | null;
  noShowPolicyId?: number | null;
  noShowPolicyName?: string | null;
  description?: string | null;
  isRefundable: boolean;
  payAtHotelAllowed: boolean;
  onlinePaymentRequired: boolean;
  minimumStayNights?: number | null;
  maximumStayNights?: number | null;
  displayOrder: number;
  status: string;
}

export interface UpsertRatePlanRequest {
  hotelId: string;
  ratePlanCode: string;
  ratePlanName: string;
  mealPlanId?: number | null;
  cancellationPolicyId?: number | null;
  noShowPolicyId?: number | null;
  description?: string | null;
  isRefundable: boolean;
  payAtHotelAllowed: boolean;
  onlinePaymentRequired: boolean;
  minimumStayNights?: number | null;
  maximumStayNights?: number | null;
  displayOrder: number;
  status?: string | null;
}

export interface TaxProfile {
  id: number;
  taxProfileCode: string;
  taxProfileName: string;
  taxType: string;
  taxPercentage: number;
  effectiveFrom: string;
  effectiveTo?: string | null;
  applicableOn: string;
  displayOrder: number;
  status: string;
}

export interface UpsertTaxProfileRequest {
  taxProfileCode: string;
  taxProfileName: string;
  taxType: string;
  taxPercentage: number;
  effectiveFrom: string;
  effectiveTo?: string | null;
  applicableOn: string;
  displayOrder: number;
  status?: string | null;
}

export interface RoomRateCalendar {
  id: string;
  hotelId: string;
  hotelName: string;
  roomTypeId: string;
  roomTypeName: string;
  ratePlanId: string;
  ratePlanName: string;
  fromDate: string;
  toDate: string;
  baseRate: number;
  extraAdultRate: number;
  extraChildRate: number;
  extraBedRate: number;
  minimumStayNights?: number | null;
  maximumStayNights?: number | null;
  stopSell: boolean;
  status: string;
}

export interface UpsertRoomRateCalendarRequest {
  hotelId: string;
  roomTypeId: string;
  ratePlanId: string;
  fromDate: string;
  toDate: string;
  baseRate: number;
  extraAdultRate: number;
  extraChildRate: number;
  extraBedRate: number;
  minimumStayNights?: number | null;
  maximumStayNights?: number | null;
  stopSell: boolean;
  status?: string | null;
}

export interface RoomInventory {
  id: string;
  hotelId: string;
  hotelName: string;
  roomTypeId: string;
  roomTypeName: string;
  inventoryDate: string;
  totalRooms: number;
  bookedRooms: number;
  blockedRooms: number;
  availableRooms: number;
  stopSell: boolean;
  status: string;
  remarks?: string | null;
}

export interface UpsertRoomInventoryRequest {
  hotelId: string;
  roomTypeId: string;
  fromDate: string;
  toDate: string;
  totalRooms: number;
  bookedRooms: number;
  blockedRooms: number;
  stopSell: boolean;
  status?: string | null;
  remarks?: string | null;
}
