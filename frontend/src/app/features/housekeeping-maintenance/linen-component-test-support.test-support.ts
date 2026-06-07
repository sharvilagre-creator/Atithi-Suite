import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import type {
  LinenApiResponse,
  LinenDashboardResponse,
  LinenDocument,
  LinenPagedResponse,
  LinenReportRow,
  LinenStockBalance,
  LinenStockLedger,
} from '../../core/models/linen-laundry.model';

export const sampleDocument: LinenDocument = {
  documentId: 'doc-1',
  documentType: 'dirty-collections',
  hotelId: 'hotel-1',
  documentNumber: 'LC-000001',
  status: 'Draft',
  documentDateTimeUtc: '2026-06-07T10:00:00Z',
  businessDate: '2026-06-07',
  roomId: 'room-1',
  roomNumber: '101',
  cleaningChargeAmount: 0,
  approvalRequired: false,
  lines: [
    {
      lineId: 'line-1',
      linenItemId: 'item-1',
      itemCode: 'TW-BATH',
      itemName: 'Bath Towel',
      quantity: 2,
      receivedCleanQuantity: 0,
      damagedQuantity: 0,
      lostQuantity: 0,
      rejectedQuantity: 0,
      replacementCost: 250,
      recoveryAmount: 0,
    },
  ],
  rowVersion: 'AAAA',
};

export function linenPageProviders(overrides: Partial<Record<keyof LinenLaundryService, unknown>> = {}) {
  const dashboard: LinenDashboardResponse = {
    hotelId: 'hotel-1',
    businessDate: '2026-06-07',
    summary: {
      cleanStock: 100,
      dirtyStock: 12,
      inLaundryStock: 6,
      damagedStock: 2,
      lostStock: 1,
      pendingOutwards: 1,
      pendingInwards: 1,
      replacementValue: 25000,
      laundryChargesMonthToDate: 1200,
    },
    lowStockItems: [stockBalance()],
    pendingLaundry: [{ ...sampleDocument, documentType: 'laundry-outwards', documentNumber: 'LO-000001', status: 'Sent' }],
  };

  const apiResponse: LinenApiResponse<LinenDocument> = { success: true, message: 'ok', data: sampleDocument };
  const page = <T>(items: T[]): LinenPagedResponse<T> => ({ hotelId: 'hotel-1', items, totalCount: items.length, pageNumber: 1, pageSize: 25 });

  const service = {
    dashboard: vi.fn(() => of(dashboard)),
    categories: vi.fn(() => of(page([{ linenItemCategoryId: 'cat-1', hotelId: 'hotel-1', categoryCode: 'BED', categoryName: 'Bedsheet', status: 'Active', rowVersion: 'AAAA' }]))),
    saveCategory: vi.fn(() => of({ success: true, message: 'ok', data: {} })),
    items: vi.fn(() => of(page([{ linenItemId: 'item-1', hotelId: 'hotel-1', linenItemCategoryId: 'cat-1', categoryName: 'Bedsheet', itemCode: 'BS-KING', itemName: 'King Bedsheet', unitOfMeasure: 'Piece', replacementCost: 450, reusable: true, trackSerialNumber: false, status: 'Active', rowVersion: 'AAAA' }]))),
    saveItem: vi.fn(() => of({ success: true, message: 'ok', data: {} })),
    locations: vi.fn(() => of(page([{ linenLocationId: 'loc-1', hotelId: 'hotel-1', locationCode: 'MAIN', locationName: 'Main Store', locationType: 'MainStore', isStockHolding: true, status: 'Active', rowVersion: 'AAAA' }]))),
    saveLocation: vi.fn(() => of({ success: true, message: 'ok', data: {} })),
    saveParLevel: vi.fn(() => of({ success: true, message: 'ok', data: {} })),
    stockBalances: vi.fn(() => of(page([stockBalance()]))),
    stockLedger: vi.fn(() => of(page([stockLedger()]))),
    saveStockAdjustment: vi.fn(() => of(apiResponse)),
    postStockAdjustment: vi.fn(() => of(apiResponse)),
    documents: vi.fn(() => of(page([sampleDocument]))),
    document: vi.fn(() => of(sampleDocument)),
    saveDocument: vi.fn(() => of(apiResponse)),
    postDocument: vi.fn(() => of(apiResponse)),
    cancelDocument: vi.fn(() => of(apiResponse)),
    approveDamageLoss: vi.fn(() => of(apiResponse)),
    createDamageLossGuestCharge: vi.fn(() => of({ success: true, message: 'ok', data: { damageLossId: 'doc-1', guestFolioChargeId: 'charge-1', created: true, message: 'created' } })),
    report: vi.fn(() => of(page<LinenReportRow>([{ hotelId: 'hotel-1', reportType: 'stock-summary', groupKey: 'Clean', groupName: 'Clean', quantity: 100, amount: 45000, documentCount: 2 }]))),
    taskSummary: vi.fn(() => of({ housekeepingTaskId: 'task-1', dirtyCollections: [sampleDocument], issues: [] })),
    ...overrides,
  };
  const auth = {
    currentUser: vi.fn(() => ({
      userId: 'user-1',
      email: 'supervisor@example.com',
      name: 'Supervisor',
      role: 'Admin',
      roles: ['Admin'],
      roleCodes: ['HOUSEKEEPING_SUPERVISOR'],
      userType: 'Staff',
      permissions: ['linen.dashboard.view'],
      hotels: [
        { hotelId: 'hotel-1', hotelName: 'Atithi Test Hotel', isPrimaryHotel: true, canAccessHotel: true },
        { hotelId: 'hotel-2', hotelName: 'City Stay', isPrimaryHotel: false, canAccessHotel: true },
      ],
      menus: [],
      selectedHotelId: 'hotel-1',
      accessToken: 'token',
      accessTokenExpiresAt: null,
    })),
  };

  return [
    provideHttpClient(),
    provideHttpClientTesting(),
    provideRouter([]),
    { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap({ hotelId: 'hotel-1' }) } } },
    { provide: AuthService, useValue: auth },
    { provide: LinenLaundryService, useValue: service },
  ];
}

export function stockBalance(): LinenStockBalance {
  return {
    linenStockBalanceId: 'balance-1',
    hotelId: 'hotel-1',
    linenItemId: 'item-1',
    itemCode: 'BS-KING',
    itemName: 'King Bedsheet',
    linenLocationId: 'loc-1',
    locationCode: 'MAIN',
    locationName: 'Main Store',
    conditionStatus: 'Clean',
    quantityOnHand: 100,
    minimumStockQty: 20,
    isLowStock: false,
    lastMovementOnUtc: '2026-06-07T10:00:00Z',
  };
}

function stockLedger(): LinenStockLedger {
  return {
    linenStockTransactionLineId: 'ledger-1',
    linenStockTransactionHeaderId: 'txn-1',
    hotelId: 'hotel-1',
    transactionNumber: 'LST-000001',
    transactionType: 'OpeningStock',
    sourceDocumentType: 'LinenStockAdjustment',
    sourceDocumentId: 'doc-1',
    sourceDocumentNumber: 'LADJ-000001',
    linenItemId: 'item-1',
    itemCode: 'BS-KING',
    itemName: 'King Bedsheet',
    toLocationName: 'Main Store',
    toConditionStatus: 'Clean',
    quantity: 100,
    postedBy: 'user-1',
    postedByName: 'Supervisor',
    postedOnUtc: '2026-06-07T10:00:00Z',
  };
}
