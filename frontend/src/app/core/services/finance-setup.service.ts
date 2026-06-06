import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import type {
  AccountGroup,
  AccountingPeriod,
  BankAccount,
  ChartOfAccount,
  FiscalYear,
  LedgerMapping,
  PostingRule,
  PostingRuleTestRequest,
  PostingRuleTestResponse,
  ReasonRequest,
  SaveAccountGroupRequest,
  SaveAccountingPeriodRequest,
  SaveBankAccountRequest,
  SaveChartOfAccountRequest,
  SaveFiscalYearRequest,
  SaveLedgerMappingRequest,
  SavePostingRuleRequest,
} from '../models/finance.model';

@Injectable({ providedIn: 'root' })
export class FinanceSetupService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/finance';

  accountGroups() {
    return this.http.get<AccountGroup[]>(`${this.baseUrl}/account-groups`);
  }

  saveAccountGroup(request: SaveAccountGroupRequest) {
    return this.http.post<AccountGroup>(`${this.baseUrl}/account-groups`, normalize(request));
  }

  chartOfAccounts(filter: Record<string, unknown>) {
    return this.http.get<ChartOfAccount[]>(`${this.baseUrl}/chart-of-accounts`, {
      params: toParams(filter),
    });
  }

  saveChartOfAccount(request: SaveChartOfAccountRequest) {
    return this.http.post<ChartOfAccount>(`${this.baseUrl}/chart-of-accounts`, normalize(request));
  }

  updateChartOfAccount(accountId: string, request: SaveChartOfAccountRequest) {
    return this.http.put<ChartOfAccount>(`${this.baseUrl}/chart-of-accounts/${accountId}`, normalize(request));
  }

  ledgerMappings(filter: Record<string, unknown>) {
    return this.http.get<LedgerMapping[]>(`${this.baseUrl}/ledger-mappings`, {
      params: toParams(filter),
    });
  }

  saveLedgerMapping(request: SaveLedgerMappingRequest) {
    return this.http.post<LedgerMapping>(`${this.baseUrl}/ledger-mappings`, normalize(request));
  }

  fiscalYears(hotelId: string) {
    return this.http.get<FiscalYear[]>(`${this.baseUrl}/fiscal-years`, {
      params: toParams({ hotelId }),
    });
  }

  saveFiscalYear(request: SaveFiscalYearRequest) {
    return this.http.post<FiscalYear>(`${this.baseUrl}/fiscal-years`, normalize(request));
  }

  accountingPeriods(hotelId: string) {
    return this.http.get<AccountingPeriod[]>(`${this.baseUrl}/accounting-periods`, {
      params: toParams({ hotelId }),
    });
  }

  saveAccountingPeriod(request: SaveAccountingPeriodRequest) {
    return this.http.post<AccountingPeriod>(`${this.baseUrl}/accounting-periods`, normalize(request));
  }

  lockAccountingPeriod(periodId: string, request: ReasonRequest) {
    return this.http.post<AccountingPeriod>(`${this.baseUrl}/accounting-periods/${periodId}/lock`, normalize(request));
  }

  reopenAccountingPeriod(periodId: string, request: ReasonRequest) {
    return this.http.post<AccountingPeriod>(`${this.baseUrl}/accounting-periods/${periodId}/reopen`, normalize(request));
  }

  postingRules(filter: Record<string, unknown>) {
    return this.http.get<PostingRule[]>(`${this.baseUrl}/posting-rules`, {
      params: toParams(filter),
    });
  }

  savePostingRule(request: SavePostingRuleRequest) {
    return this.http.post<PostingRule>(`${this.baseUrl}/posting-rules`, normalize(request));
  }

  testPostingRule(postingRuleId: string, request: PostingRuleTestRequest) {
    return this.http.post<PostingRuleTestResponse>(`${this.baseUrl}/posting-rules/${postingRuleId}/test`, normalize(request));
  }

  bankAccounts(hotelId: string) {
    return this.http.get<BankAccount[]>(`${this.baseUrl}/bank-accounts`, {
      params: toParams({ hotelId }),
    });
  }

  saveBankAccount(request: SaveBankAccountRequest) {
    return this.http.post<BankAccount>(`${this.baseUrl}/bank-accounts`, normalize(request));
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
