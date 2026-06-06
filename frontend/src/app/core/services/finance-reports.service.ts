import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  CashBankLedgerEntry,
  CashierShiftSession,
  CloseCashierShiftRequest,
  FinanceReportQuery,
  FinanceStatementRow,
  GeneralLedgerRow,
  OpenCashierShiftRequest,
  ReceivableAgeingBucket,
  ReceivableEntry,
  ReasonRequest,
  TaxLedgerEntry,
  TrialBalanceRow,
} from '../models/finance.model';

@Injectable({ providedIn: 'root' })
export class FinanceReportsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/finance';

  receivables(filter: Record<string, unknown>) {
    return this.http.get<ReceivableEntry[]>(`${this.baseUrl}/receivables`, {
      params: toParams(filter),
    });
  }

  receivableAgeing(filter: Record<string, unknown>) {
    return this.http.get<ReceivableAgeingBucket[]>(`${this.baseUrl}/receivables/ageing`, {
      params: toParams(filter),
    });
  }

  cashBankLedger(filter: Record<string, unknown>) {
    return this.http.get<CashBankLedgerEntry[]>(`${this.baseUrl}/cash-bank-ledger`, {
      params: toParams(filter),
    });
  }

  cashierShifts(filter: Record<string, unknown>) {
    return this.http.get<CashierShiftSession[]>(`${this.baseUrl}/cashier-shifts`, {
      params: toParams(filter),
    });
  }

  openCashierShift(request: OpenCashierShiftRequest) {
    return this.http.post<CashierShiftSession>(`${this.baseUrl}/cashier-shifts`, normalize(request));
  }

  closeCashierShift(cashierShiftSessionId: string, request: CloseCashierShiftRequest) {
    return this.http.post<CashierShiftSession>(`${this.baseUrl}/cashier-shifts/${cashierShiftSessionId}/close`, normalize(request));
  }

  approveCashierShift(cashierShiftSessionId: string, request: ReasonRequest) {
    return this.http.post<CashierShiftSession>(`${this.baseUrl}/cashier-shifts/${cashierShiftSessionId}/approve`, normalize(request));
  }

  gstOutputRegister(query: FinanceReportQuery) {
    return this.http.get<TaxLedgerEntry[]>(`${this.baseUrl}/tax/gst-output-register`, {
      params: toParams(query),
    });
  }

  trialBalance(query: FinanceReportQuery) {
    return this.http.get<TrialBalanceRow[]>(`${this.baseUrl}/reports/trial-balance`, {
      params: toParams(query),
    });
  }

  generalLedger(query: FinanceReportQuery) {
    return this.http.get<GeneralLedgerRow[]>(`${this.baseUrl}/reports/general-ledger`, {
      params: toParams(query),
    });
  }

  profitLoss(query: FinanceReportQuery) {
    return this.http.get<FinanceStatementRow[]>(`${this.baseUrl}/reports/profit-loss`, {
      params: toParams(query),
    });
  }

  balanceSheet(query: FinanceReportQuery) {
    return this.http.get<FinanceStatementRow[]>(`${this.baseUrl}/reports/balance-sheet`, {
      params: toParams(query),
    });
  }

  cashBook(query: FinanceReportQuery) {
    return this.http.get<GeneralLedgerRow[]>(`${this.baseUrl}/reports/cash-book`, {
      params: toParams(query),
    });
  }

  dayBook(query: FinanceReportQuery) {
    return this.http.get<GeneralLedgerRow[]>(`${this.baseUrl}/reports/day-book`, {
      params: toParams(query),
    });
  }

  bankBook(query: FinanceReportQuery) {
    return this.http.get<GeneralLedgerRow[]>(`${this.baseUrl}/reports/bank-book`, {
      params: toParams(query),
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
    Object.entries(payload).map(([key, value]) => {
      if (typeof value !== 'string') {
        return [key, value];
      }

      const trimmed = value.trim();
      return [key, trimmed === '' ? null : trimmed];
    })
  ) as T;
}
