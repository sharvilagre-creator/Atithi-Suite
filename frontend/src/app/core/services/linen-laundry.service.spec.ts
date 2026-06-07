import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LinenLaundryService } from './linen-laundry.service';

describe('LinenLaundryService', () => {
  let service: LinenLaundryService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(LinenLaundryService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads dashboard, masters, balances, and ledger with query params', () => {
    service.dashboard('hotel-1', { businessDate: '2026-06-07' }).subscribe();
    service.categories('hotel-1', { search: ' sheet ', pageSize: 10 }).subscribe();
    service.items('hotel-1', { categoryId: 'cat-1', status: 'Active' }).subscribe();
    service.locations('hotel-1', { locationType: 'MainStore', stockHoldingOnly: true }).subscribe();
    service.stockBalances('hotel-1', { conditionStatus: 'Clean', lowStockOnly: true }).subscribe();
    service.stockLedger('hotel-1', { transactionType: 'OpeningStock' }).subscribe();

    http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/housekeeping/linen/dashboard' && req.params.get('businessDate') === '2026-06-07')
      .flush({ hotelId: 'hotel-1', businessDate: '2026-06-07', summary: {}, lowStockItems: [], pendingLaundry: [] });
    http.expectOne(req => req.url.endsWith('/categories') && req.params.get('search') === 'sheet' && req.params.get('pageSize') === '10')
      .flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });
    http.expectOne(req => req.url.endsWith('/items') && req.params.get('categoryId') === 'cat-1')
      .flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });
    http.expectOne(req => req.url.endsWith('/locations') && req.params.get('stockHoldingOnly') === 'true')
      .flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });
    http.expectOne(req => req.url.endsWith('/stock-balances') && req.params.get('lowStockOnly') === 'true')
      .flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });
    http.expectOne(req => req.url.endsWith('/stock-ledger') && req.params.get('transactionType') === 'OpeningStock')
      .flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });
  });

  it('saves master payloads with trimmed text and nullable ids', () => {
    service.saveCategory('hotel-1', { categoryCode: ' bed ', categoryName: ' Bedsheets ', description: '  ', status: 'Active' }).subscribe();
    service.saveItem('hotel-1', {
      linenItemCategoryId: 'cat-1',
      itemCode: ' dbl ',
      itemName: ' Double Sheet ',
      unitOfMeasure: ' Piece ',
      replacementCost: 450,
      reusable: true,
      trackSerialNumber: false,
      status: 'Active',
    }).subscribe();
    service.saveLocation('hotel-1', { locationCode: ' ms ', locationName: ' Main Store ', locationType: 'MainStore', roomId: '', isStockHolding: true, status: 'Active' }).subscribe();

    const category = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/categories');
    expect(category.request.body.categoryCode).toBe('bed');
    expect(category.request.body.description).toBeNull();
    category.flush({ success: true, message: 'ok', data: {} });

    const item = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/items');
    expect(item.request.body.itemCode).toBe('dbl');
    expect(item.request.body.unitOfMeasure).toBe('Piece');
    item.flush({ success: true, message: 'ok', data: {} });

    const location = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/locations');
    expect(location.request.body.locationCode).toBe('ms');
    expect(location.request.body.roomId).toBeNull();
    location.flush({ success: true, message: 'ok', data: {} });
  });

  it('uses document action routes and normalizes document lines', () => {
    service.saveDocument('hotel-1', 'dirty-collections', {
      roomId: ' room-1 ',
      dirtyDestinationLocationId: ' dirty-1 ',
      cleaningChargeAmount: 0,
      approvalRequired: false,
      remarks: ' collect ',
      lines: [{
        linenItemId: 'item-1',
        quantity: 2,
        receivedCleanQuantity: 0,
        damagedQuantity: 0,
        lostQuantity: 0,
        rejectedQuantity: 0,
        replacementCost: 0,
        recoveryAmount: 0,
        remarks: '  ',
      }],
    }).subscribe();
    service.postDocument('hotel-1', 'dirty-collections', 'doc-1', { businessDate: '2026-06-07', remarks: ' post ' }).subscribe();
    service.cancelDocument('hotel-1', 'dirty-collections', 'doc-1', { remarks: ' cancel ' }).subscribe();

    const save = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/dirty-collections');
    expect(save.request.method).toBe('POST');
    expect(save.request.body.roomId).toBe('room-1');
    expect(save.request.body.dirtyDestinationLocationId).toBe('dirty-1');
    expect(save.request.body.lines[0].remarks).toBeNull();
    save.flush({ success: true, message: 'ok', data: {} });

    const post = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/dirty-collections/doc-1/post');
    expect(post.request.body.remarks).toBe('post');
    post.flush({ success: true, message: 'ok', data: {} });

    const cancel = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/dirty-collections/doc-1/cancel');
    expect(cancel.request.body.remarks).toBe('cancel');
    cancel.flush({ success: true, message: 'ok', data: {} });
  });

  it('uses damage approval, guest charge, reports, and task summary routes', () => {
    service.approveDamageLoss('hotel-1', 'damage-1', { approved: true, remarks: ' ok ' }).subscribe();
    service.createDamageLossGuestCharge('hotel-1', 'damage-1', { description: ' guest towel charge ' }).subscribe();
    service.report('hotel-1', 'damage-loss', { fromDate: '2026-06-01', toDate: '2026-06-07' }).subscribe();
    service.taskSummary('hotel-1', 'task-1').subscribe();

    const approve = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/damage-loss/damage-1/approve');
    expect(approve.request.body.approved).toBe(true);
    expect(approve.request.body.remarks).toBe('ok');
    approve.flush({ success: true, message: 'ok', data: {} });

    const charge = http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/damage-loss/damage-1/create-guest-charge');
    expect(charge.request.body.description).toBe('guest towel charge');
    charge.flush({ success: true, message: 'ok', data: {} });

    http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/housekeeping/linen/reports/damage-loss' && req.params.get('fromDate') === '2026-06-01')
      .flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });
    http.expectOne('/api/v1/hotels/hotel-1/housekeeping/linen/tasks/task-1/summary')
      .flush({ housekeepingTaskId: 'task-1', dirtyCollections: [], issues: [] });
  });
});
