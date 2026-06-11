export interface BookingQuoteRequest {
  hotelId: string;
  roomTypeId: string;
  ratePlanId: string;
  checkInDate: string;
  checkoutDate: string;
  adults: number;
  children: number;
  rooms: number;
  extraBeds: number;
  promoCode?: string | null;
  availabilityOptionId?: string | null;
  roomLines?: BookingQuoteRoomLineRequest[];
}

export interface BookingQuoteRoomLineRequest {
  lineNumber: number;
  roomTypeId: string;
  ratePlanId: string;
  rooms: number;
  numberOfRooms?: number;
  adults: number;
  children: number;
  extraBeds: number;
  availabilityOptionId?: string | null;
}

export interface BookingQuoteResponse {
  quoteId: string;
  hotelId: string;
  roomTypeId: string;
  ratePlanId: string;
  checkInDate: string;
  checkoutDate: string;
  nights: number;
  rooms: number;
  adults: number;
  children: number;
  extraBeds: number;
  currencyCode: string;
  roomCharges: number;
  extraAdultAmount: number;
  extraChildAmount: number;
  extraBedAmount: number;
  discountAmount: number;
  taxAmount: number;
  grandTotalAmount: number;
  advanceRequiredAmount: number;
  balanceAmount: number;
  promo?: QuotePromoEvaluationSummary | null;
  cancellationPolicy?: QuotePolicySummary | null;
  noShowPolicy?: QuotePolicySummary | null;
  nightlyBreakdown: NightlyQuoteBreakdown[];
  roomLines?: BookingQuoteRoomLineResponse[];
  message: string;
}

export interface BookingQuoteRoomLineResponse {
  lineIndex: number;
  lineNumber: number;
  roomTypeId: string;
  ratePlanId: string;
  rooms: number;
  numberOfRooms: number;
  adults: number;
  children: number;
  extraBeds: number;
  currencyCode: string;
  roomCharges: number;
  extraAdultAmount: number;
  extraChildAmount: number;
  extraBedAmount: number;
  discountAmount: number;
  taxAmount: number;
  lineTotalAmount: number;
  cancellationPolicy?: QuotePolicySummary | null;
  noShowPolicy?: QuotePolicySummary | null;
  nightlyBreakdown: NightlyQuoteBreakdown[];
}

export interface NightlyQuoteBreakdown {
  date: string;
  baseRate: number;
  rooms: number;
  roomCharge: number;
  extraAdults: number;
  extraAdultRate: number;
  extraAdultAmount: number;
  extraChildren: number;
  extraChildRate: number;
  extraChildAmount: number;
  extraBeds: number;
  extraBedRate: number;
  extraBedAmount: number;
  discountAmount: number;
  taxProfileId?: number | null;
  taxAmount: number;
  totalAmount: number;
}

export interface QuotePromoEvaluationSummary {
  code: string;
  applied: boolean;
  discountType?: string | null;
  discountValue?: number | null;
  discountAmount: number;
  message: string;
}

export interface QuotePolicySummary {
  id: number;
  name: string;
  policyType?: string | null;
  summary: string;
  refundAllowed: boolean;
  freeCancellationBeforeHours: number;
  chargeType: string;
  chargeValue: number;
}
