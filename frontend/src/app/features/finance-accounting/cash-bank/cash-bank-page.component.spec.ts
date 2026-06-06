import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { AuthState } from '../../../core/models/auth.model';
import { FinanceReportsService } from '../../../core/services/finance-reports.service';
import { CashBankPageComponent } from './cash-bank-page.component';

describe('CashBankPageComponent', () => {
  let fixture: ComponentFixture<CashBankPageComponent>;
  let component: CashBankPageComponent;
  let finance: { cashBankLedger: ReturnType<typeof vi.fn> };
  const hotelName = 'Atithi Grand Convention And Riverside Finance Operations Hotel';

  beforeEach(async () => {
    finance = { cashBankLedger: vi.fn(() => of([])) };

    await TestBed.configureTestingModule({
      imports: [CashBankPageComponent],
      providers: [
        { provide: FinanceReportsService, useValue: finance },
        { provide: AuthService, useValue: { currentUser: signal(authState(hotelName)) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(CashBankPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('is available for cash, bank, and gateway clearing ledger review', () => {
    expect(CashBankPageComponent).toBeDefined();
    expect((CashBankPageComponent as { ɵcmp?: { standalone?: boolean } }).ɵcmp?.standalone).toBe(true);
  });

  it('renders the finance KPI band with long hotel context', () => {
    const kpiValues = Array.from(fixture.nativeElement.querySelectorAll('.finance-kpi strong'))
      .map(value => (value as HTMLElement).textContent?.trim());

    expect(kpiValues).toContain(hotelName);
  });

  it('clears hotel-scoped bank account filters when the hotel changes', () => {
    component.bankAccountId = 'bank-account-old';

    component.changeHotel('hotel-2');

    expect(component.bankAccountId).toBe('');
    expect(finance.cashBankLedger).toHaveBeenLastCalledWith({
      hotelId: 'hotel-2',
      bankAccountId: '',
      reconciliationStatus: '',
    });
  });
});

function authState(hotelName: string): AuthState {
  return {
    userId: 'user-1',
    name: 'Finance User',
    role: 'Admin',
    roles: ['Admin'],
    roleCodes: ['ACCOUNTANT'],
    userType: 'Staff',
    permissions: [],
    hotels: [
      { hotelId: 'hotel-1', hotelName, canAccessHotel: true, isPrimaryHotel: true },
      { hotelId: 'hotel-2', hotelName: 'Second Hotel', canAccessHotel: true, isPrimaryHotel: false },
    ],
    menus: [],
    selectedHotelId: 'hotel-1',
    accessToken: 'token',
  };
}
