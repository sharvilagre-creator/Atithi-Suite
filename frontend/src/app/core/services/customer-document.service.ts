import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  CustomerDocument,
  CustomerIdProofUploadResponse,
  CustomerInvoice,
  CustomerReceipt,
} from '../models/customer-api.model';

@Injectable({ providedIn: 'root' })
export class CustomerDocumentService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/customer';

  voucher(bookingId: string) {
    return this.http.get<CustomerDocument>(`${this.baseUrl}/bookings/${bookingId}/voucher`);
  }

  invoices(bookingId: string) {
    return this.http.get<CustomerInvoice[]>(`${this.baseUrl}/bookings/${bookingId}/invoices`);
  }

  invoice(invoiceId: string) {
    return this.http.get<CustomerInvoice>(`${this.baseUrl}/invoices/${invoiceId}`);
  }

  invoiceDownload(invoiceId: string) {
    return this.http.get<CustomerInvoice>(`${this.baseUrl}/invoices/${invoiceId}/download`);
  }

  receipt(paymentId: string) {
    return this.http.get<CustomerReceipt>(`${this.baseUrl}/payments/${paymentId}/receipt`);
  }

  receiptDownload(paymentId: string) {
    return this.http.get<CustomerReceipt>(`${this.baseUrl}/payments/${paymentId}/receipt/download`);
  }

  uploadIdProof(bookingId: string, input: CustomerIdProofUploadInput) {
    const body = new FormData();
    body.set('documentTypeId', String(input.documentTypeId));
    body.set('documentNumber', input.documentNumber.trim());
    if (input.issuingCountry?.trim()) body.set('issuingCountry', input.issuingCountry.trim());
    body.set('file', input.file);
    return this.http.post<CustomerIdProofUploadResponse>(`${this.baseUrl}/bookings/${bookingId}/id-proof`, body);
  }
}

export interface CustomerIdProofUploadInput {
  documentTypeId: number;
  documentNumber: string;
  issuingCountry?: string | null;
  file: File;
}
