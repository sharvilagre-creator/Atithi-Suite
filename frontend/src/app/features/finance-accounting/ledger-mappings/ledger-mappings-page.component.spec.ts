import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { AuthService } from '../../../core/auth/auth.service';
import type { AuthState } from '../../../core/models/auth.model';
import type { ChartOfAccount, LedgerMapping } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { LedgerMappingsPageComponent } from './ledger-mappings-page.component';

describe('LedgerMappingsPageComponent', () => {
  let fixture: ComponentFixture<LedgerMappingsPageComponent>;
  let component: LedgerMappingsPageComponent;
  let finance: {
    chartOfAccounts: ReturnType<typeof vi.fn>;
    ledgerMappings: ReturnType<typeof vi.fn>;
    saveLedgerMapping: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    finance = {
      chartOfAccounts: vi.fn(() => of([account()])),
      ledgerMappings: vi.fn(() => of([mapping()])),
      saveLedgerMapping: vi.fn(() => of(mapping())),
    };

    await TestBed.configureTestingModule({
      imports: [LedgerMappingsPageComponent],
      providers: [
        { provide: FinanceSetupService, useValue: finance },
        { provide: AuthService, useValue: { currentUser: signal(authState()) } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(LedgerMappingsPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads active accounts and ledger mappings for the primary hotel', () => {
    expect(component.hotels[0].hotelName).toBe('Atithi Grand');
    expect(component.hotelId).toBe('hotel-1');
    expect(finance.chartOfAccounts).toHaveBeenCalledWith({ hotelId: 'hotel-1', status: 'Active' });
    expect(finance.ledgerMappings).toHaveBeenCalledWith({ hotelId: 'hotel-1', mappingType: '', status: 'Active' });
    expect(component.accounts[0].accountCode).toBe('4100');
    expect(component.mappings[0].sourceKey).toBe('ROOM');
  });

  it('edits and saves mapping payloads with the active hotel', () => {
    component.edit(mapping({ ledgerMappingId: 'mapping-2', sourceKey: 'FOOD' }));
    component.form.accountId = 'account-1';
    component.save();

    expect(finance.saveLedgerMapping).toHaveBeenCalledWith(expect.objectContaining({
      ledgerMappingId: 'mapping-2',
      hotelId: 'hotel-1',
      sourceKey: 'FOOD',
      accountId: 'account-1',
    }));
  });
});

function authState(): AuthState {
  return {
    userId: 'user-1',
    name: 'Finance User',
    role: 'Admin',
    roles: ['Admin'],
    roleCodes: ['ACCOUNTANT'],
    userType: 'HotelAdmin',
    permissions: ['finance.ledger-mapping.view', 'finance.ledger-mapping.manage'],
    selectedHotelId: 'hotel-1',
    accessToken: 'token',
    menus: [],
    hotels: [
      { hotelId: 'hotel-1', hotelName: 'Atithi Grand', isPrimaryHotel: true, canAccessHotel: true },
      { hotelId: 'hotel-2', hotelName: 'City Stay', isPrimaryHotel: false, canAccessHotel: true },
    ],
  };
}

function account(overrides: Partial<ChartOfAccount> = {}): ChartOfAccount {
  return {
    accountId: 'account-1',
    hotelId: 'hotel-1',
    accountGroupId: 'group-1',
    accountCode: '4100',
    accountName: 'Room Revenue',
    accountType: 'Revenue',
    normalBalance: 'Credit',
    isControlAccount: false,
    allowManualPosting: true,
    isSystemAccount: false,
    status: 'Active',
    ...overrides,
  };
}

function mapping(overrides: Partial<LedgerMapping> = {}): LedgerMapping {
  return {
    ledgerMappingId: 'mapping-1',
    hotelId: 'hotel-1',
    mappingType: 'Revenue',
    sourceKey: 'ROOM',
    sourceName: 'Room Revenue',
    accountId: 'account-1',
    accountCode: '4100',
    accountName: 'Room Revenue',
    effectiveFrom: '2026-04-01',
    effectiveTo: null,
    status: 'Active',
    ...overrides,
  };
}
