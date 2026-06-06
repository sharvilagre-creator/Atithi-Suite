import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { AuthState } from '../../../core/models/auth.model';
import type { AccountGroup, ChartOfAccount } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { ChartOfAccountsPageComponent } from './chart-of-accounts-page.component';

describe('ChartOfAccountsPageComponent', () => {
  let fixture: ComponentFixture<ChartOfAccountsPageComponent>;
  let component: ChartOfAccountsPageComponent;

  it('is available as a standalone finance setup screen', () => {
    expect(ChartOfAccountsPageComponent).toBeDefined();
  });

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChartOfAccountsPageComponent],
      providers: [
        {
          provide: FinanceSetupService,
          useValue: {
            accountGroups: vi.fn(() => of([accountGroup()])),
            chartOfAccounts: vi.fn(() => of([])),
            saveChartOfAccount: vi.fn(() => of(chartAccount())),
            updateChartOfAccount: vi.fn(() => of(chartAccount())),
          },
        },
        { provide: AuthService, useValue: { currentUser: signal(authState()) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ChartOfAccountsPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('keeps the account form collapsed until new or edit is selected', () => {
    expect(component.showForm).toBe(false);
    expect(fixture.nativeElement.querySelector('form.finance-form')).toBeNull();

    component.startNew();
    fixture.detectChanges();

    expect(component.showForm).toBe(true);
    expect(fixture.nativeElement.querySelector('form.finance-form')).not.toBeNull();

    component.cancelForm();
    fixture.detectChanges();

    expect(component.showForm).toBe(false);
    expect(fixture.nativeElement.querySelector('form.finance-form')).toBeNull();
  });

  it('opens edit mode with the selected account values', () => {
    component.edit(chartAccount({ accountCode: '1100', accountName: 'Cash on Hand' }));

    expect(component.showForm).toBe(true);
    expect(component.form.accountCode).toBe('1100');
    expect(component.form.accountName).toBe('Cash on Hand');
  });
});

function accountGroup(overrides: Partial<AccountGroup> = {}): AccountGroup {
  return {
    accountGroupId: 'group-1',
    groupCode: 'AST',
    groupName: 'Assets',
    accountClass: 'Asset',
    displayOrder: 1,
    status: 'Active',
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

function chartAccount(overrides: Partial<ChartOfAccount> = {}): ChartOfAccount {
  return {
    accountId: 'account-1',
    hotelId: 'hotel-1',
    accountGroupId: 'group-1',
    accountCode: '1000',
    accountName: 'Bank',
    accountType: 'Asset',
    normalBalance: 'Debit',
    isControlAccount: false,
    allowManualPosting: true,
    isSystemAccount: false,
    status: 'Active',
    ...overrides,
  };
}
