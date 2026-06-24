import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  WalkInAvailabilityRequest,
  WalkInAvailabilityResponse,
  WalkInBookingRequest,
  WalkInBookingResponse,
  WalkInDocumentUploadResponse,
  WalkInGuestSearchResult,
  WalkInQuoteRequest,
  WalkInQuoteResponse,
} from '../models/walk-in-booking.model';

@Injectable({ providedIn: 'root' })
export class WalkInBookingService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/bookings/walk-in';

  quote(request: WalkInQuoteRequest) {
    return this.http.post<WalkInQuoteResponse>(`${this.baseUrl}/quote`, normalizeQuote(request));
  }

  checkAvailability(request: WalkInAvailabilityRequest) {
    return this.http.post<WalkInAvailabilityResponse>(`${this.baseUrl}/check-availability`, normalizeAvailability(request));
  }

  searchGuests(query: { hotelId?: string | null; mobileNumber?: string | null; documentNumber?: string | null; query?: string | null }) {
    let params = new HttpParams();
    if (query.hotelId) params = params.set('hotelId', query.hotelId);
    if (query.mobileNumber?.trim()) params = params.set('mobileNumber', query.mobileNumber.trim());
    if (query.documentNumber?.trim()) params = params.set('documentNumber', query.documentNumber.trim());
    if (query.query?.trim()) params = params.set('query', query.query.trim());
    return this.http.get<WalkInGuestSearchResult[]>('/api/v1/guests/search', { params });
  }

  submit(request: WalkInBookingRequest) {
    return this.http.post<WalkInBookingResponse>(this.baseUrl, normalizeSubmit(request));
  }

  uploadIdProof(file: File, hotelId?: string | null) {
    const body = new FormData();
    body.append('file', file, file.name);
    let params = new HttpParams();
    if (hotelId) params = params.set('hotelId', hotelId);
    return this.http.post<WalkInDocumentUploadResponse>(`${this.baseUrl}/document-upload`, body, { params });
  }

  downloadIdProof(fileUrl: string) {
    return this.http.get(fileUrl, { responseType: 'blob' });
  }
}

function normalizeQuote(request: WalkInQuoteRequest): WalkInQuoteRequest {
  const roomLines = normalizeRoomLines(request.roomLines);

  return {
    ...request,
    adults: Number(request.adults || 1),
    children: Number(request.children || 0),
    infants: Number(request.infants || 0),
    roomId: request.roomId || null,
    roomHoldId: request.roomHoldId || null,
    roomHoldToken: request.roomHoldToken || null,
    extraBedRequired: !!request.extraBedRequired,
    extraBedCount: Number(request.extraBedCount || 0),
    roomLines,
    paymentOption: request.paymentOption || 'PayAtHotel',
  };
}

function normalizeAvailability(request: WalkInAvailabilityRequest): WalkInAvailabilityRequest {
  return {
    ...request,
    adults: Number(request.adults || 1),
    children: Number(request.children || 0),
    infants: Number(request.infants || 0),
    ratePlanId: request.ratePlanId || null,
    roomHoldToken: request.roomHoldToken || null,
  };
}

function normalizeSubmit(request: WalkInBookingRequest): WalkInBookingRequest {
  const roomLines = normalizeRoomLines(request.roomLines);

  return {
    ...request,
    quoteId: request.quoteId || null,
    quoteToken: request.quoteToken || null,
    bookingType: 'WalkIn',
    bookingSourceId: Number(request.bookingSourceId || 5),
    adults: Number(request.adults || 1),
    children: Number(request.children || 0),
    infants: Number(request.infants || 0),
    roomId: request.roomId || null,
    roomHoldId: request.roomHoldId || null,
    roomHoldToken: request.roomHoldToken || null,
    extraBedRequired: !!request.extraBedRequired,
    extraBedCount: Number(request.extraBedCount || 0),
    roomLines,
    vehicleNumber: request.vehicleNumber?.trim() || null,
    specialRequest: request.specialRequest?.trim() || null,
    action: request.action || 'ConfirmAndCheckIn',
    guest: {
      ...request.guest,
      customerId: request.guest.customerId || null,
      guestId: request.guest.guestId || null,
      customerTypeId: Number(request.guest.customerTypeId || 1),
      guestTypeId: Number(request.guest.guestTypeId || 1),
      guestCategoryId: request.guest.guestCategoryId ? Number(request.guest.guestCategoryId) : null,
      firstName: request.guest.firstName.trim(),
      lastName: request.guest.lastName?.trim() || null,
      mobileNumber: request.guest.mobileNumber.trim(),
      email: request.guest.email?.trim() || null,
      gender: request.guest.gender || null,
      nationality: request.guest.nationality?.trim() || 'Indian',
      addressLine: request.guest.addressLine?.trim() || null,
      city: request.guest.city?.trim() || null,
      state: request.guest.state?.trim() || null,
      country: request.guest.country?.trim() || 'India',
      postalCode: request.guest.postalCode?.trim() || null,
      documentTypeId: request.guest.documentTypeId ? Number(request.guest.documentTypeId) : null,
      documentNumber: request.guest.documentNumber?.trim() || null,
      documentFileName: request.guest.documentFileName?.trim() || null,
      documentFileUrl: request.guest.documentFileUrl?.trim() || null,
      documentFileStoragePath: request.guest.documentFileStoragePath?.trim() || null,
      remarks: request.guest.remarks?.trim() || null,
    },
    payment: {
      ...request.payment,
      paymentOption: request.payment.paymentOption || 'PayAtHotel',
      paymentMethodId: request.payment.paymentMethodId ? Number(request.payment.paymentMethodId) : null,
      paymentMode: request.payment.paymentMode || 'PayAtHotel',
      paymentAmount: Number(request.payment.paymentAmount || 0),
      depositAmount: Number(request.payment.depositAmount || 0),
      transactionReference: request.payment.transactionReference?.trim() || null,
      remarks: request.payment.remarks?.trim() || null,
    },
  };
}

function normalizeRoomLines(roomLines?: WalkInBookingRequest['roomLines']) {
  return (roomLines || [])
    .filter(line => line.roomTypeId && line.ratePlanId && line.roomId)
    .map((line, index) => ({
      ...line,
      lineNumber: Number(line.lineNumber || index + 1),
      adults: Number(line.adults || 1),
      children: Number(line.children || 0),
      infants: Number(line.infants || 0),
      extraBedRequired: !!line.extraBedRequired,
      extraBedCount: Number(line.extraBedCount || 0),
      roomPreference: line.roomPreference?.trim() || null,
    }));
}
