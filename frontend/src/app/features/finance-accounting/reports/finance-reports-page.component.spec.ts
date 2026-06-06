import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { AuthState } from '../../../core/models/auth.model';
import { FinanceReportsService } from '../../../core/services/finance-reports.service';
import { FinanceReportsPageComponent } from './finance-reports-page.component';

describe('FinanceReportsPageComponent', () => {
  let finance: { trialBalance: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    finance = { trialBalance: vi.fn(() => of([])) };

    TestBed.configureTestingModule({
      providers: [
        { provide: FinanceReportsService, useValue: finance },
        { provide: AuthService, useValue: { currentUser: signal(authState()) } },
      ],
    });
  });

  it('is available for ledger, book, and statement reports', () => {
    expect(FinanceReportsPageComponent).toBeDefined();
    expect((FinanceReportsPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });

  it('clears hotel-scoped account filters when the hotel changes', () => {
    const component = TestBed.runInInjectionContext(() => new FinanceReportsPageComponent());
    component.accountId = 'account-old';

    component.changeHotel('hotel-2');

    expect(component.accountId).toBe('');
    expect(finance.trialBalance).toHaveBeenLastCalledWith({
      hotelId: 'hotel-2',
      accountId: '',
      fromDate: component.fromDate,
      toDate: component.toDate,
      asOfDate: component.toDate,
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
