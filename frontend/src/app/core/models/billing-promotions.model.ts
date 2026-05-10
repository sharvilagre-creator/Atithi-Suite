export interface BillingPromotionsListQuery {
  page: number;
  size: number;
  sort?: string;
  search?: string;
  status?: string;
  hotelId?: string;
  discountType?: string;
}

export interface BillingPromotionsPagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  size: number;
  pageSize: number;
}

export interface BillingPromotionsLookup {
  id: string;
  code: string;
  name: string;
  status: string;
  parentId?: string | null;
}

export interface BillingPromotionsLookups {
  hotels: BillingPromotionsLookup[];
  roomTypes: BillingPromotionsLookup[];
  ratePlans: BillingPromotionsLookup[];
  discountTypes: string[];
  statuses: string[];
}

export interface PaymentMethodMaster {
  id: number;
  paymentMethodCode: string;
  paymentMethodName: string;
  requiresReferenceNumber: boolean;
  isOnline: boolean;
  displayOrder: number;
  status: string;
}

export interface UpsertPaymentMethodRequest {
  paymentMethodCode: string;
  paymentMethodName: string;
  requiresReferenceNumber: boolean;
  isOnline: boolean;
  displayOrder: number;
  status?: string | null;
}

export interface PromoCodeMaster {
  id: string;
  hotelId: string;
  hotelName: string;
  promoCode: string;
  promoName: string;
  discountType: string;
  discountValue: number;
  minimumBookingAmount?: number | null;
  maximumDiscountAmount?: number | null;
  validFrom: string;
  validTo: string;
  usageLimit?: number | null;
  perCustomerLimit?: number | null;
  usedCount: number;
  applicableRoomTypeIds: string[];
  applicableRatePlanIds: string[];
  status: string;
  description?: string | null;
}

export interface UpsertPromoCodeRequest {
  hotelId: string;
  promoCode: string;
  promoName: string;
  discountType: string;
  discountValue: number;
  minimumBookingAmount?: number | null;
  maximumDiscountAmount?: number | null;
  validFrom: string;
  validTo: string;
  usageLimit?: number | null;
  perCustomerLimit?: number | null;
  applicableRoomTypeIds: string[];
  applicableRatePlanIds: string[];
  status?: string | null;
  description?: string | null;
}
