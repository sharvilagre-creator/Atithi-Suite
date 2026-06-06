import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  FinancePagedResult,
  JournalEntry,
  ManualJournalRequest,
  PostingLog,
  PostingQueueItem,
  ReasonRequest,
  SourcePostingRequest,
} from '../models/finance.model';

@Injectable({ providedIn: 'root' })
export class FinancePostingService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/finance';

  queue(filter: Record<string, unknown>) {
    return this.http.get<FinancePagedResult<PostingQueueItem>>(`${this.baseUrl}/posting-queue`, {
      params: toParams(filter),
    });
  }

  logs(filter: Record<string, unknown>) {
    return this.http.get<PostingLog[]>(`${this.baseUrl}/posting-logs`, {
      params: toParams(filter),
    });
  }

  queueSource(request: SourcePostingRequest) {
    return this.http.post<PostingQueueItem>(`${this.baseUrl}/postings/source`, normalize(request));
  }

  queueItem(postingQueueId: string) {
    return this.http.get<PostingQueueItem>(`${this.baseUrl}/posting-queue/${postingQueueId}`);
  }

  queueInvoice(invoiceId: string, hotelId: string, postingDate?: string | null) {
    return this.http.post<PostingQueueItem>(`${this.baseUrl}/postings/invoice/${invoiceId}`, {}, {
      params: toParams({ hotelId, postingDate }),
    });
  }

  queuePayment(paymentId: string, hotelId: string, postingDate?: string | null) {
    return this.http.post<PostingQueueItem>(`${this.baseUrl}/postings/payment/${paymentId}`, {}, {
      params: toParams({ hotelId, postingDate }),
    });
  }

  queueRefund(refundId: string, hotelId: string, postingDate?: string | null) {
    return this.http.post<PostingQueueItem>(`${this.baseUrl}/postings/refund/${refundId}`, {}, {
      params: toParams({ hotelId, postingDate }),
    });
  }

  retry(postingQueueId: string) {
    return this.http.post<PostingQueueItem>(`${this.baseUrl}/postings/retry/${postingQueueId}`, {});
  }

  journals(filter: Record<string, unknown>) {
    return this.http.get<FinancePagedResult<JournalEntry>>(`${this.baseUrl}/journals`, {
      params: toParams(filter),
    });
  }

  journal(journalEntryId: string) {
    return this.http.get<JournalEntry>(`${this.baseUrl}/journals/${journalEntryId}`);
  }

  createManualJournal(request: ManualJournalRequest) {
    return this.http.post<JournalEntry>(`${this.baseUrl}/journals`, normalize(request));
  }

  reverseJournal(journalEntryId: string, request: ReasonRequest) {
    return this.http.post<JournalEntry>(`${this.baseUrl}/journals/${journalEntryId}/reverse`, normalize(request));
  }
}

function toParams(filter: object) {
  let params = new HttpParams();
  Object.entries(filter).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, `${value}`.trim());
    }
  });
  return params;
}

function normalize<T extends object>(payload: T): T {
  return Object.fromEntries(
    Object.entries(payload).map(([key, value]) => [key, typeof value === 'string' ? value.trim() : value])
  ) as T;
}
