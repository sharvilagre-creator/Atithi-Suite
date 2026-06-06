import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { AuthState } from '../../../core/models/auth.model';
import { FinanceReconciliationService } from '../../../core/services/finance-reconciliation.service';
import { BankReconciliationPageComponent } from './bank-reconciliation-page.component';

describe('BankReconciliationPageComponent', () => {
  let finance: { lines: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    finance = { lines: vi.fn(() => of([])) };

    TestBed.configureTestingModule({
      providers: [
        { provide: FinanceReconciliationService, useValue: finance },
        { provide: AuthService, useValue: { currentUser: signal(authState()) } },
      ],
    });
  });

  it('is available for import, candidate, match, and ignore workflows', () => {
    expect(BankReconciliationPageComponent).toBeDefined();
    expect((BankReconciliationPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });

  it('clears hotel-scoped bank and selected line state when the hotel changes', () => {
    const component = TestBed.runInInjectionContext(() => new BankReconciliationPageComponent());
    component.bankAccountId = 'bank-account-old';
    component.selectedLineId = 'line-old';
    component.cashBankLedgerEntryId = 'entry-old';

    component.changeHotel('hotel-2');

    expect(component.bankAccountId).toBe('');
    expect(component.selectedLineId).toBe('');
    expect(component.cashBankLedgerEntryId).toBe('');
    expect(finance.lines).toHaveBeenLastCalledWith({
      hotelId: 'hotel-2',
      bankAccountId: '',
      matchStatus: 'Unmatched',
    });
  });
});

function authState(): AuthState {
  return {
    userId: 'user-1',
    name: 'Finance User',
    role: 'Admin',
    roles: ['Admin'],
    roleCodes: ['ACCOUNTANT'],
    userType: 'Staff',
    permissions: [],
    hotels: [
      { hotelId: 'hotel-1', hotelName: 'Atithi Test Hotel', canAccessHotel: true, isPrimaryHotel: true },
      { hotelId: 'hotel-2', hotelName: 'Second Hotel', canAccessHotel: true, isPrimaryHotel: false },
    ],
    menus: [],
    selectedHotelId: 'hotel-1',
    accessToken: 'token',
  };
}
