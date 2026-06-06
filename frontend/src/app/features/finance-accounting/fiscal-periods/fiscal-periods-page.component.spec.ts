import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { AuthState } from '../../../core/models/auth.model';
import type { AccountingPeriod, FiscalYear } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { FiscalPeriodsPageComponent } from './fiscal-periods-page.component';

describe('FiscalPeriodsPageComponent', () => {
  let fixture: ComponentFixture<FiscalPeriodsPageComponent>;
  let component: FiscalPeriodsPageComponent;
  let finance: {
    fiscalYears: ReturnType<typeof vi.fn>;
    accountingPeriods: ReturnType<typeof vi.fn>;
    saveFiscalYear: ReturnType<typeof vi.fn>;
    saveAccountingPeriod: ReturnType<typeof vi.fn>;
    lockAccountingPeriod: ReturnType<typeof vi.fn>;
    reopenAccountingPeriod: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    finance = {
      fiscalYears: vi.fn(() => of([fiscalYear()])),
      accountingPeriods: vi.fn(() => of([accountingPeriod()])),
      saveFiscalYear: vi.fn(() => of(fiscalYear())),
      saveAccountingPeriod: vi.fn(() => of(accountingPeriod())),
      lockAccountingPeriod: vi.fn(() => of(accountingPeriod({ periodStatus: 'Locked' }))),
      reopenAccountingPeriod: vi.fn(() => of(accountingPeriod({ periodStatus: 'Open' }))),
    };

    await TestBed.configureTestingModule({
      imports: [FiscalPeriodsPageComponent],
      providers: [
        { provide: FinanceSetupService, useValue: finance },
        { provide: AuthService, useValue: { currentUser: signal(authState()) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(FiscalPeriodsPageComponent);
    component = fixture.componentInstance;
    component.hotelId = 'hotel-1';
    fixture.detectChanges();
  });

  it('loads fiscal years and accounting periods for a hotel', () => {
    expect(finance.fiscalYears).toHaveBeenCalledWith('hotel-1');
    expect(finance.accountingPeriods).toHaveBeenCalledWith('hotel-1');
    expect(component.fiscalYears.length).toBe(1);
    expect(component.periods.length).toBe(1);
  });

  it('requires a reason before locking or reopening a period', () => {
    component.lock(accountingPeriod());

    expect(component.errorMessage).toContain('Reason is required');
    expect(finance.lockAccountingPeriod).not.toHaveBeenCalled();

    component.statusReasons['period-1'] = 'Month end close';
    component.lock(accountingPeriod());

    expect(finance.lockAccountingPeriod).toHaveBeenCalledWith('period-1', { reason: 'Month end close' });
  });
});

function fiscalYear(overrides: Partial<FiscalYear> = {}): FiscalYear {
  return {
    fiscalYearId: 'fy-1',
    hotelId: 'hotel-1',
    fiscalYearCode: 'FY26',
    fiscalYearName: 'Financial Year 2026',
    startDate: '2026-04-01',
    endDate: '2027-03-31',
    isCurrent: true,
    fiscalYearStatus: 'Open',
    ...overrides,
  };
}

function authState(): AuthState {
  return {
    userId: 'user-1',
    name: 'Finance User',
    role: 'Admin',
    roles: ['Admin'],
    roleCodes: ['ACCOUNTANT'],
    userType: 'Staff',
    permissions: [],
    hotels: [{ hotelId: 'hotel-1', hotelName: 'Atithi Test Hotel', canAccessHotel: true, isPrimaryHotel: true }],
    menus: [],
    selectedHotelId: 'hotel-1',
    accessToken: 'token',
  };
}

function accountingPeriod(overrides: Partial<AccountingPeriod> = {}): AccountingPeriod {
  return {
    accountingPeriodId: 'period-1',
    fiscalYearId: 'fy-1',
    hotelId: 'hotel-1',
    periodCode: 'JUN26',
    periodName: 'June 2026',
    startDate: '2026-06-01',
    endDate: '2026-06-30',
    periodStatus: 'Open',
    ...overrides,
  };
}
