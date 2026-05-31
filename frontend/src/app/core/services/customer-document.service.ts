import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map } from 'rxjs';
import type {
  CustomerDocument,
  CustomerIdProofUploadResponse,
  CustomerInvoice,
  CustomerReceipt,
} from '../models/customer-api.model';
import { unwrapCustomerEnvelope } from './customer-booking-api.service';

@Injectable({ providedIn: 'root' })
export class CustomerDocumentService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/customer';

  voucher(bookingId: string) {
    return this.http.get<CustomerDocument>(`${this.baseUrl}/bookings/${bookingId}/voucher`).pipe(map(unwrapCustomerEnvelope));
  }

  documents(bookingId: string) {
    return this.http.get<CustomerDocument[]>(`${this.baseUrl}/bookings/${bookingId}/documents`).pipe(map(unwrapCustomerEnvelope));
  }

  invoices(bookingId: string) {
    return this.http.get<CustomerInvoice[]>(`${this.baseUrl}/bookings/${bookingId}/invoices`).pipe(map(unwrapCustomerEnvelope));
  }

  latestInvoice(bookingId: string) {
    return this.http.get<CustomerInvoice>(`${this.baseUrl}/bookings/${bookingId}/invoice`).pipe(map(unwrapCustomerEnvelope));
  }

  invoice(invoiceId: string) {
    return this.http.get<CustomerInvoice>(`${this.baseUrl}/invoices/${invoiceId}`).pipe(map(unwrapCustomerEnvelope));
  }

  invoiceDownload(invoiceId: string) {
    return this.http.get<CustomerInvoice>(`${this.baseUrl}/invoices/${invoiceId}/download`).pipe(map(unwrapCustomerEnvelope));
  }

  receipt(paymentId: string) {
    return this.http.get<CustomerReceipt>(`${this.baseUrl}/payments/${paymentId}/receipt`).pipe(map(unwrapCustomerEnvelope));
  }

  receipts(bookingId: string) {
    return this.http.get<CustomerReceipt[]>(`${this.baseUrl}/bookings/${bookingId}/receipts`).pipe(map(unwrapCustomerEnvelope));
  }

  receiptDownload(paymentId: string) {
    return this.http.get<CustomerReceipt>(`${this.baseUrl}/payments/${paymentId}/receipt/download`).pipe(map(unwrapCustomerEnvelope));
  }

  uploadIdProof(bookingId: string, input: CustomerIdProofUploadInput) {
    const body = new FormData();
    body.set('documentTypeId', String(input.documentTypeId));
    body.set('documentNumber', input.documentNumber.trim());
    if (input.issuingCountry?.trim()) body.set('issuingCountry', input.issuingCountry.trim());
    body.set('file', input.file);
    return this.http.post<CustomerIdProofUploadResponse>(`${this.baseUrl}/bookings/${bookingId}/id-proof`, body)
      .pipe(map(unwrapCustomerEnvelope));
  }

  uploadDocument(bookingId: string, input: CustomerDocumentUploadInput) {
    const body = new FormData();
    if (input.documentTypeId !== undefined && input.documentTypeId !== null) {
      body.set('documentTypeId', String(input.documentTypeId));
    }
    if (input.documentType?.trim()) body.set('documentType', input.documentType.trim());
    body.set('documentNumber', input.documentNumber.trim());
    if (input.issuingCountry?.trim()) body.set('issuingCountry', input.issuingCountry.trim());
    body.set('file', input.file);
    return this.http.post<CustomerIdProofUploadResponse>(`${this.baseUrl}/bookings/${bookingId}/documents`, body)
      .pipe(map(unwrapCustomerEnvelope));
  }

  deleteDocument(bookingId: string, documentId: string) {
    return this.http.delete<void>(`${this.baseUrl}/bookings/${bookingId}/documents/${documentId}`);
  }
}

export interface CustomerIdProofUploadInput {
  documentTypeId: number;
  documentNumber: string;
  issuingCountry?: string | null;
  file: File;
}

export interface CustomerDocumentUploadInput {
  documentTypeId?: number | null;
  documentNumber: string;
  documentType?: string | null;
  issuingCountry?: string | null;
  file: File;
}
