import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import type {
  ConfirmReservationRequest,
  ConfirmReservationResponse,
  NewReservationRequest,
  NewReservationResponse,
} from '../models/new-reservation.model';

@Injectable({ providedIn: 'root' })
export class NewReservationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/bookings';

  create(request: NewReservationRequest) {
    return this.http.post<NewReservationResponse>(this.baseUrl, normalizeCreateRequest(request));
  }

  confirm(bookingId: string, request: ConfirmReservationRequest) {
    return this.http.post<ConfirmReservationResponse>(`${this.baseUrl}/${bookingId}/confirm`, normalizeConfirmRequest(request));
  }
}

function normalizeCreateRequest(request: NewReservationRequest): NewReservationRequest {
  return {
    ...request,
    quoteId: request.quoteId || null,
    availabilityOptionId: request.availabilityOptionId || null,
    corporateCustomerId: request.corporateCustomerId || null,
    travelAgentId: request.travelAgentId || null,
    sourceReferenceNumber: request.sourceReferenceNumber?.trim() || null,
    bookingSourceId: Number(request.bookingSourceId ?? 0),
    adults: Number(request.adults),
    children: Number(request.children ?? 0),
    infants: Number(request.infants ?? 0),
    rooms: Number(request.rooms),
    totalRooms: Number(request.totalRooms ?? request.rooms),
    extraBeds: Number(request.extraBeds ?? 0),
    currencyCode: request.currencyCode || 'INR',
    promoCode: request.promoCode?.trim() || null,
    specialRequest: request.specialRequest?.trim() || request.specialRequests?.trim() || null,
    specialRequests: request.specialRequests?.trim() || request.specialRequest?.trim() || null,
    bookingAction: request.bookingAction || (request.confirmBooking === false ? 'SaveDraft' : 'ConfirmBooking'),
    confirmBooking: request.confirmBooking !== false,
    sendEmail: !!request.sendEmail,
    sendSms: !!request.sendSms,
    sendWhatsApp: !!request.sendWhatsApp,
    holdExpiresOnUtc: request.holdExpiresOnUtc || null,
    assignedRoomId: request.assignedRoomId || null,
    customer: {
      ...request.customer,
      customerId: request.customer.customerId || null,
      customerTypeId: Number(request.customer.customerTypeId ?? 0),
      firstName: request.customer.firstName?.trim() || null,
      lastName: request.customer.lastName?.trim() || null,
      phone: request.customer.phone?.trim() || request.customer.mobileNumber?.trim() || null,
      mobileNumber: request.customer.mobileNumber?.trim() || request.customer.phone?.trim() || '',
      email: request.customer.email?.trim() || null,
    },
    roomLines: (request.roomLines?.length ? request.roomLines : [{
      lineNumber: 1,
      roomTypeId: request.roomTypeId,
      ratePlanId: request.ratePlanId,
      numberOfRooms: Number(request.rooms),
      adults: Number(request.adults),
      children: Number(request.children ?? 0),
      extraBedRequired: Number(request.extraBeds ?? 0) > 0,
      extraBedCount: Number(request.extraBeds ?? 0),
      roomPreference: null,
    }]).map(line => ({
      ...line,
      lineNumber: Number(line.lineNumber ?? 1),
      numberOfRooms: Number(line.numberOfRooms ?? request.rooms),
      adults: Number(line.adults ?? request.adults),
      children: Number(line.children ?? request.children ?? 0),
      extraBedRequired: !!line.extraBedRequired,
      extraBedCount: Number(line.extraBedCount ?? request.extraBeds ?? 0),
      roomPreference: line.roomPreference?.trim() || null,
    })),
    guests: request.guests.map(guest => ({
      ...guest,
      guestInputId: Number(guest.guestInputId ?? 0),
      guestId: guest.guestId || null,
      guestTypeId: Number(guest.guestTypeId ?? 0),
      firstName: guest.firstName.trim(),
      lastName: guest.lastName?.trim() || null,
      age: guest.age == null ? null : Number(guest.age),
      gender: guest.gender?.trim() || null,
      isPrimaryGuest: guest.isPrimaryGuest || guest.isPrimary,
      roomLineNumber: guest.roomLineNumber == null ? null : Number(guest.roomLineNumber),
      phone: guest.phone?.trim() || null,
      mobileNumber: guest.mobileNumber?.trim() || guest.phone?.trim() || null,
      email: guest.email?.trim() || null,
      roomLineIndex: Number(guest.roomLineIndex ?? 0),
      documents: (guest.documents ?? []).map(document => ({
        ...document,
        guestInputId: Number(document.guestInputId ?? guest.guestInputId ?? 0),
        documentTypeId: Number(document.documentTypeId),
        documentNumber: document.documentNumber?.trim() || '',
        issuingCountry: document.issuingCountry?.trim() || null,
      })),
    })),
    payment: request.payment
      ? {
          ...request.payment,
          paymentMethodId: request.payment.paymentMethodId == null ? null : Number(request.payment.paymentMethodId),
          amount: Number(request.payment.amount ?? 0),
          paymentAmount: Number(request.payment.paymentAmount ?? request.payment.amount ?? 0),
          currencyCode: request.payment.currencyCode || request.currencyCode || 'INR',
          transactionReference: request.payment.transactionReference?.trim() || null,
        }
      : null,
  };
}

function normalizeConfirmRequest(request: ConfirmReservationRequest): ConfirmReservationRequest {
  return {
    ...request,
    paymentMethodId: request.paymentMethodId == null ? null : Number(request.paymentMethodId),
    amountPaid: Number(request.amountPaid ?? 0),
    transactionReference: request.transactionReference?.trim() || null,
    remarks: request.remarks?.trim() || null,
    confirmAndCheckIn: !!request.confirmAndCheckIn,
    assignedRoomId: request.assignedRoomId || null,
  };
}
