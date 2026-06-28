import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import type {
  CustomerApiEnvelope,
  CustomerAvailabilityOption,
  CustomerAvailabilitySearchRequest,
  CustomerAvailabilitySearchResponse,
  BookingPaymentStatus,
  CustomerBookingCreateRequest,
  CustomerBookingDetail,
  CustomerBookingListQuery,
  CustomerBookingQuoteRequest,
  CustomerBookingRoomLineInput,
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
  CustomerReview,
  CustomerReviewSubmitRequest,
  PublicHotelDetail,
  PublicHotelSearchQuery,
  PublicHotelSummary,
  PublicLanguage,
  PublicReviewSummary,
  PublicRoomType,
  PublicSiteConfig,
  PublicTheme,
} from '../models/customer-api.model';

export interface PublicSeoMetadata {
  title: string;
  description: string;
  slug: string;
  languageCode: string;
  translationFallbackUsed: boolean;
}

@Injectable({ providedIn: 'root' })
export class CustomerBookingApiService {
  private readonly http = inject(HttpClient);
  private readonly publicUrl = '/api/v1/public';
  private readonly customerUrl = '/api/v1/customer';

  searchHotels(query: Partial<PublicHotelSearchQuery>) {
    return this.http.get<CustomerPagedResult<PublicHotelSummary>>(`${this.publicUrl}/hotels`, {
      params: toParams(normalizeQuery(query)),
    }).pipe(map(unwrapCustomerEnvelope));
  }

  getHotel(hotelId: string) {
    return this.http.get<PublicHotelDetail>(`${this.publicUrl}/hotels/${hotelId}`).pipe(map(unwrapCustomerEnvelope));
  }

  getHotelRooms(hotelId: string) {
    return this.http.get<PublicRoomType[]>(`${this.publicUrl}/hotels/${hotelId}/rooms`).pipe(map(unwrapCustomerEnvelope));
  }

  getRoom(hotelId: string, roomTypeId: string) {
    return this.http.get<PublicRoomType>(`${this.publicUrl}/hotels/${hotelId}/rooms/${roomTypeId}`).pipe(map(unwrapCustomerEnvelope));
  }

  getHotelAmenities(hotelId: string) {
    return this.http.get<string[]>(`${this.publicUrl}/hotels/${hotelId}/amenities`).pipe(map(unwrapCustomerEnvelope));
  }

  getHotelPolicies(hotelId: string) {
    return this.http.get<string[]>(`${this.publicUrl}/hotels/${hotelId}/policies`).pipe(map(unwrapCustomerEnvelope));
  }

  getHotelGallery(hotelId: string) {
    return this.http.get<string[]>(`${this.publicUrl}/hotels/${hotelId}/gallery`).pipe(map(unwrapCustomerEnvelope));
  }

  getHotelTheme(hotelId: string) {
    return this.http.get<PublicTheme>(`${this.publicUrl}/hotels/${hotelId}/theme`).pipe(map(unwrapCustomerEnvelope));
  }

  getSiteConfig() {
    return this.http.get<PublicSiteConfig>(`${this.publicUrl}/site-config`).pipe(map(unwrapCustomerEnvelope));
  }

  getLanguages() {
    return this.http.get<PublicLanguage[]>(`${this.publicUrl}/languages`).pipe(map(unwrapCustomerEnvelope));
  }

  getTheme() {
    return this.http.get<PublicTheme>(`${this.publicUrl}/theme`).pipe(map(unwrapCustomerEnvelope));
  }

  buildHotelSeoMetadata(hotel: PublicHotelSummary): PublicSeoMetadata {
    return {
      title: firstText(hotel.seoTitle, hotel.hotelName, 'Atithi Suite'),
      description: firstText(hotel.seoDescription, hotel.description, hotel.city, hotel.hotelName),
      slug: firstText(hotel.slug, stableSlug(hotel.hotelName), hotel.hotelId),
      languageCode: firstText(hotel.languageCode, 'en-IN'),
      translationFallbackUsed: Boolean(hotel.translationFallbackUsed),
    };
  }

  buildRoomSeoMetadata(room: PublicRoomType, hotel?: PublicHotelSummary | null): PublicSeoMetadata {
    const hotelName = hotel?.hotelName ?? 'Atithi Suite';
    return {
      title: firstText(room.seoTitle, room.roomTypeName, hotelName),
      description: firstText(room.seoDescription, room.description, hotel?.seoDescription, `${room.roomTypeName} at ${hotelName}`),
      slug: firstText(room.slug, stableSlug(room.roomTypeName), room.roomTypeId),
      languageCode: firstText(room.languageCode, hotel?.languageCode, 'en-IN'),
      translationFallbackUsed: Boolean(room.translationFallbackUsed ?? hotel?.translationFallbackUsed),
    };
  }

  getHotelReviews(hotelId: string) {
    return this.http.get<PublicReviewSummary>(`${this.publicUrl}/hotels/${hotelId}/reviews`).pipe(map(unwrapCustomerEnvelope));
  }

  searchAvailability(request: CustomerAvailabilitySearchRequest) {
    return this.http.post<CustomerAvailabilitySearchResponse>(
      `${this.publicUrl}/availability/search`,
      normalizeAvailability(request)
    ).pipe(map(unwrapCustomerEnvelope));
  }

  quote(request: CustomerBookingQuoteRequest) {
    return this.http.post<CustomerAvailabilityOption>(`${this.publicUrl}/bookings/quote`, normalizeQuote(request))
      .pipe(map(unwrapCustomerEnvelope));
  }

  createBooking(request: CustomerBookingCreateRequest) {
    const body = normalizeCreate(request);
    return this.http.post<CustomerBookingResponse>(`${this.customerUrl}/bookings`, body, withIdempotency(body.idempotencyKey))
      .pipe(map(unwrapCustomerEnvelope));
  }

  createOnlineBooking(request: CustomerBookingCreateRequest) {
    const body = normalizeCreate({
      ...request,
      paymentOption: 'PayNow',
      termsAccepted: request.termsAccepted ?? true,
    });
    return this.http.post<CustomerBookingResponse>(`${this.customerUrl}/bookings/online`, body, withIdempotency(body.idempotencyKey))
      .pipe(map(unwrapCustomerEnvelope));
  }

  listBookings(query: Partial<CustomerBookingListQuery> = {}) {
    return this.http.get<CustomerPagedResult<CustomerBookingSummary>>(`${this.customerUrl}/bookings`, {
      params: toParams(query),
    }).pipe(map(unwrapCustomerEnvelope));
  }

  getBooking(bookingId: string) {
    return this.http.get<CustomerBookingDetail>(`${this.customerUrl}/bookings/${bookingId}`).pipe(map(unwrapCustomerEnvelope));
  }

  getBookingByReference(bookingNumber: string) {
    return this.http.get<CustomerBookingDetail>(
      `${this.customerUrl}/bookings/by-reference/${encodeURIComponent(bookingNumber.trim())}`
    ).pipe(map(unwrapCustomerEnvelope));
  }

  quoteCancellation(bookingId: string, request: CustomerCancellationQuoteRequest) {
    return this.http.post<CustomerCancellationQuote>(
      `${this.customerUrl}/bookings/${bookingId}/cancel-quote`,
      trimPayload(request)
    ).pipe(map(unwrapCustomerEnvelope));
  }

  cancelBooking(bookingId: string, request: CustomerCancelBookingRequest) {
    const body = trimPayload(request);
    return this.http.post<CustomerBookingDetail>(`${this.customerUrl}/bookings/${bookingId}/cancel`, body, withIdempotency(body.idempotencyKey))
      .pipe(map(unwrapCustomerEnvelope));
  }

  initiatePayment(bookingId: string, request: CustomerPaymentInitiateRequest) {
    const body = trimPayload(request);
    return this.http.post<CustomerPaymentSession>(
      `${this.customerUrl}/bookings/${bookingId}/payments/initiate`,
      body,
      withIdempotency(body.idempotencyKey)
    ).pipe(map(unwrapCustomerEnvelope));
  }

  createPaymentSession(bookingId: string, request: CustomerPaymentInitiateRequest) {
    const body = trimPayload(request);
    return this.http.post<CustomerPaymentSession>(
      `${this.customerUrl}/bookings/${bookingId}/payment-session`,
      body,
      withIdempotency(body.idempotencyKey)
    ).pipe(map(unwrapCustomerEnvelope));
  }

  payBalance(bookingId: string, request: CustomerPaymentInitiateRequest) {
    const body = trimPayload({ ...request, paymentPurpose: 'PayBalance' });
    return this.http.post<CustomerPaymentSession>(
      `${this.customerUrl}/bookings/${bookingId}/pay-balance`,
      body,
      withIdempotency(body.idempotencyKey)
    ).pipe(map(unwrapCustomerEnvelope));
  }

  getPaymentStatus(bookingId: string) {
    return this.http.get<BookingPaymentStatus>(`${this.customerUrl}/bookings/${bookingId}/payment-status`)
      .pipe(map(unwrapCustomerEnvelope));
  }

  getPaymentSession(paymentSessionId: string) {
    return this.http.get<CustomerPaymentSession>(`${this.customerUrl}/payment-sessions/${paymentSessionId}`)
      .pipe(map(unwrapCustomerEnvelope));
  }

  confirmPayment(bookingId: string, request: CustomerPaymentConfirmRequest) {
    return this.http.post<CustomerPaymentSession>(
      `${this.customerUrl}/bookings/${bookingId}/payments/confirm`,
      trimPayload(request)
    ).pipe(map(unwrapCustomerEnvelope));
  }

  paymentHistory(bookingId: string) {
    return this.http.get<CustomerPaymentHistory[]>(`${this.customerUrl}/bookings/${bookingId}/payments`)
      .pipe(map(unwrapCustomerEnvelope));
  }

  submitReview(bookingId: string, request: CustomerReviewSubmitRequest) {
    const body = trimPayload(request);
    return this.http.post<CustomerReview>(`${this.customerUrl}/bookings/${bookingId}/review`, body, withIdempotency(body.idempotencyKey))
      .pipe(map(unwrapCustomerEnvelope));
  }

  getReview(bookingId: string) {
    return this.http.get<CustomerReview>(`${this.customerUrl}/bookings/${bookingId}/review`)
      .pipe(map(unwrapCustomerEnvelope));
  }
}

export interface CustomerMobileHeaderInput {
  appVersion?: string | null;
  deviceId?: string | null;
  platform?: string | null;
}

export function customerMobileHeaders(input: CustomerMobileHeaderInput = {}): HttpHeaders {
  let headers = new HttpHeaders();
  if (input.appVersion) headers = headers.set('X-App-Version', input.appVersion.trim());
  if (input.deviceId) headers = headers.set('X-Device-Id', input.deviceId.trim());
  if (input.platform) headers = headers.set('X-Platform', input.platform.trim());
  return headers;
}

export function unwrapCustomerEnvelope<T>(response: T | CustomerApiEnvelope<T>): T {
  if (response && typeof response === 'object' && 'success' in response && 'data' in response) {
    return (response as CustomerApiEnvelope<T>).data;
  }

  return response as T;
}

function firstText(...values: Array<string | null | undefined>) {
  return values.map(value => `${value ?? ''}`.trim()).find(Boolean) ?? '';
}

function stableSlug(value: string | null | undefined) {
  return firstText(value)
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');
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
    roomLines: normalizeRoomLines(request.roomLines),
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
    roomLines: normalizeRoomLines(request.roomLines),
    specialRequests: trimToNull(request.specialRequests),
    sendEmail: request.sendEmail ?? true,
    sendSms: request.sendSms ?? false,
    sendWhatsApp: request.sendWhatsApp ?? false,
  };
}

function normalizeRoomLines(roomLines: CustomerBookingRoomLineInput[] | undefined): CustomerBookingRoomLineInput[] {
  return roomLines?.map((line, index) => ({
    ...line,
    lineNumber: Number(line.lineNumber ?? index + 1),
    roomTypeId: trimToNull(line.roomTypeId) ?? '',
    ratePlanId: trimToNull(line.ratePlanId) ?? '',
    rooms: Number(line.rooms ?? line.numberOfRooms ?? 1),
    numberOfRooms: Number(line.numberOfRooms ?? line.rooms ?? 1),
    adults: Number(line.adults ?? 1),
    children: Number(line.children ?? 0),
    extraBeds: Number(line.extraBeds ?? 0),
    availabilityOptionId: trimToNull(line.availabilityOptionId),
    quoteToken: trimToNull(line.quoteToken),
  })) ?? [];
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

function withIdempotency(idempotencyKey?: string | null) {
  const normalized = trimToNull(idempotencyKey);
  return normalized ? { headers: new HttpHeaders({ 'Idempotency-Key': normalized }) } : {};
}
