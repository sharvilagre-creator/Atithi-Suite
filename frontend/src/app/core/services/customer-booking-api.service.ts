import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  CustomerAvailabilityOption,
  CustomerAvailabilitySearchRequest,
  CustomerAvailabilitySearchResponse,
  BookingPaymentStatus,
  CustomerBookingCreateRequest,
  CustomerBookingDetail,
  CustomerBookingListQuery,
  CustomerBookingQuoteRequest,
  CustomerBookingResponse,
  CustomerBookingSummary,
  CustomerCancelBookingRequest,
  CustomerCancellationQuote,
  CustomerCancellationQuoteRequest,
  CustomerPagedResult,
  CustomerPaymentConfirmRequest,
  CustomerPaymentHistory,
  CustomerPaymentInitiateRequest,
  CustomerPaymentSession,
  PublicHotelDetail,
  PublicHotelSearchQuery,
  PublicHotelSummary,
  PublicRoomType,
} from '../models/customer-api.model';

@Injectable({ providedIn: 'root' })
export class CustomerBookingApiService {
  private readonly http = inject(HttpClient);
  private readonly publicUrl = '/api/v1/public';
  private readonly customerUrl = '/api/v1/customer';

  searchHotels(query: Partial<PublicHotelSearchQuery>) {
    return this.http.get<CustomerPagedResult<PublicHotelSummary>>(`${this.publicUrl}/hotels`, {
      params: toParams(normalizeQuery(query)),
    });
  }

  getHotel(hotelId: string) {
    return this.http.get<PublicHotelDetail>(`${this.publicUrl}/hotels/${hotelId}`);
  }

  getRoom(hotelId: string, roomTypeId: string) {
    return this.http.get<PublicRoomType>(`${this.publicUrl}/hotels/${hotelId}/rooms/${roomTypeId}`);
  }

  searchAvailability(request: CustomerAvailabilitySearchRequest) {
    return this.http.post<CustomerAvailabilitySearchResponse>(
      `${this.publicUrl}/availability/search`,
      normalizeAvailability(request)
    );
  }

  quote(request: CustomerBookingQuoteRequest) {
    return this.http.post<CustomerAvailabilityOption>(`${this.publicUrl}/bookings/quote`, normalizeQuote(request));
  }

  createBooking(request: CustomerBookingCreateRequest) {
    return this.http.post<CustomerBookingResponse>(`${this.customerUrl}/bookings`, normalizeCreate(request));
  }

  createOnlineBooking(request: CustomerBookingCreateRequest) {
    return this.http.post<CustomerBookingResponse>(`${this.customerUrl}/bookings/online`, normalizeCreate({
      ...request,
      paymentOption: 'PayNow',
      termsAccepted: request.termsAccepted ?? true,
    }));
  }

  listBookings(query: Partial<CustomerBookingListQuery> = {}) {
    return this.http.get<CustomerPagedResult<CustomerBookingSummary>>(`${this.customerUrl}/bookings`, {
      params: toParams(query),
    });
  }

  getBooking(bookingId: string) {
    return this.http.get<CustomerBookingDetail>(`${this.customerUrl}/bookings/${bookingId}`);
  }

  getBookingByReference(bookingNumber: string) {
    return this.http.get<CustomerBookingDetail>(
      `${this.customerUrl}/bookings/by-reference/${encodeURIComponent(bookingNumber.trim())}`
    );
  }

  quoteCancellation(bookingId: string, request: CustomerCancellationQuoteRequest) {
    return this.http.post<CustomerCancellationQuote>(
      `${this.customerUrl}/bookings/${bookingId}/cancellation-quote`,
      trimPayload(request)
    );
  }

  cancelBooking(bookingId: string, request: CustomerCancelBookingRequest) {
    return this.http.post<CustomerBookingDetail>(`${this.customerUrl}/bookings/${bookingId}/cancel`, trimPayload(request));
  }

  initiatePayment(bookingId: string, request: CustomerPaymentInitiateRequest) {
    return this.http.post<CustomerPaymentSession>(
      `${this.customerUrl}/bookings/${bookingId}/payments/initiate`,
      trimPayload(request)
    );
  }

  createPaymentSession(bookingId: string, request: CustomerPaymentInitiateRequest) {
    return this.http.post<CustomerPaymentSession>(
      `${this.customerUrl}/bookings/${bookingId}/payment-session`,
      trimPayload(request)
    );
  }

  getPaymentStatus(bookingId: string) {
    return this.http.get<BookingPaymentStatus>(`${this.customerUrl}/bookings/${bookingId}/payment-status`);
  }

  getPaymentSession(paymentSessionId: string) {
    return this.http.get<CustomerPaymentSession>(`${this.customerUrl}/payment-sessions/${paymentSessionId}`);
  }

  confirmPayment(bookingId: string, request: CustomerPaymentConfirmRequest) {
    return this.http.post<CustomerPaymentSession>(
      `${this.customerUrl}/bookings/${bookingId}/payments/confirm`,
      trimPayload(request)
    );
  }

  paymentHistory(bookingId: string) {
    return this.http.get<CustomerPaymentHistory[]>(`${this.customerUrl}/bookings/${bookingId}/payments`);
  }
}

function normalizeQuery(query: Partial<PublicHotelSearchQuery>): Partial<PublicHotelSearchQuery> {
  return {
    ...query,
    destination: trimToNull(query.destination),
    checkInDate: trimToNull(query.checkInDate),
    checkoutDate: trimToNull(query.checkoutDate),
    adults: Number(query.adults ?? 2),
    children: Number(query.children ?? 0),
    rooms: Number(query.rooms ?? 1),
    amenities: query.amenities?.map(item => item.trim()).filter(Boolean) ?? [],
    propertyTypes: query.propertyTypes?.map(item => item.trim()).filter(Boolean) ?? [],
    sort: trimToNull(query.sort),
    page: Number(query.page ?? 1),
    pageSize: Number(query.pageSize ?? 20),
  };
}

function normalizeAvailability(request: CustomerAvailabilitySearchRequest): CustomerAvailabilitySearchRequest {
  return {
    ...request,
    adults: Number(request.adults),
    children: Number(request.children ?? 0),
    rooms: Number(request.rooms),
    roomTypeId: trimToNull(request.roomTypeId),
    ratePlanId: trimToNull(request.ratePlanId),
    promoCode: trimToNull(request.promoCode),
  };
}

function normalizeQuote(request: CustomerBookingQuoteRequest): CustomerBookingQuoteRequest {
  return {
    ...normalizeAvailability(request),
    roomTypeId: request.roomTypeId,
    ratePlanId: request.ratePlanId,
    extraBeds: Number(request.extraBeds ?? 0),
    availabilityOptionId: trimToNull(request.availabilityOptionId),
  };
}

function normalizeCreate(request: CustomerBookingCreateRequest): CustomerBookingCreateRequest {
  return {
    ...request,
    children: Number(request.children ?? 0),
    infants: Number(request.infants ?? 0),
    rooms: Number(request.rooms),
    extraBeds: Number(request.extraBeds ?? 0),
    promoCode: trimToNull(request.promoCode),
    availabilityOptionId: trimToNull(request.availabilityOptionId),
    quoteToken: trimToNull(request.quoteToken),
    gatewayProviderCode: trimToNull(request.gatewayProviderCode),
    idempotencyKey: trimToNull(request.idempotencyKey),
    termsAccepted: request.termsAccepted ?? request.paymentOption === 'PayNow',
    guest: trimPayload(request.guest),
    additionalGuests: request.additionalGuests?.map(trimPayload) ?? [],
    specialRequests: trimToNull(request.specialRequests),
    sendEmail: request.sendEmail ?? true,
    sendSms: request.sendSms ?? false,
    sendWhatsApp: request.sendWhatsApp ?? false,
  };
}

function toParams(source: Record<string, unknown>) {
  let params = new HttpParams();
  Object.entries(source).forEach(([key, value]) => {
    if (Array.isArray(value)) {
      value.filter(item => item !== undefined && item !== null && item !== '').forEach(item => {
        params = params.append(key, String(item));
      });
      return;
    }

    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, String(value).trim());
    }
  });
  return params;
}

function trimPayload<T extends object>(source: T): T {
  return Object.entries(source as Record<string, unknown>).reduce((acc, [key, value]) => {
    acc[key as keyof T] = (typeof value === 'string' ? trimToNull(value) : value) as T[keyof T];
    return acc;
  }, { ...source });
}

function trimToNull(value: unknown): string | null {
  if (value === undefined || value === null) return null;
  return String(value).trim() || null;
}
