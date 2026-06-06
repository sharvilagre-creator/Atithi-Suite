import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  BankMatchRequest,
  BankReconciliationImportRequest,
  BankReconciliationLine,
  CashBankLedgerEntry,
  ReasonRequest,
} from '../models/finance.model';

@Injectable({ providedIn: 'root' })
export class FinanceReconciliationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/finance';

  lines(filter: Record<string, unknown>) {
    return this.http.get<BankReconciliationLine[]>(`${this.baseUrl}/bank-reconciliation-lines`, {
      params: toParams(filter),
    });
  }

  importLines(request: BankReconciliationImportRequest) {
    return this.http.post<BankReconciliationLine[]>(`${this.baseUrl}/bank-reconciliation-lines`, normalize(request));
  }

  match(lineId: string, request: BankMatchRequest) {
    return this.http.post<BankReconciliationLine>(`${this.baseUrl}/bank-reconciliation-lines/${lineId}/match`, normalize(request));
  }

  ignore(lineId: string, request: ReasonRequest) {
    return this.http.post<BankReconciliationLine>(`${this.baseUrl}/bank-reconciliation-lines/${lineId}/ignore`, normalize(request));
  }

  candidates(filter: Record<string, unknown>) {
    return this.http.get<CashBankLedgerEntry[]>(`${this.baseUrl}/bank-reconciliation-lines/candidates`, {
      params: toParams(filter),
    });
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
