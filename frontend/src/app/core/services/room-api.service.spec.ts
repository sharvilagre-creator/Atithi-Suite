import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RoomApiService } from './room-api.service';

describe('RoomApiService', () => {
  let service: RoomApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [RoomApiService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RoomApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists bed types with trimmed query params', () => {
    service.listBedTypes({ page: 2, size: 5, search: ' king ' }).subscribe(result => {
      expect(result.items[0].bedTypeCode).toBe('KING');
    });

    const req = http.expectOne('/api/v1/bed-types?page=2&size=5&search=king');
    expect(req.request.method).toBe('GET');
    req.flush({ items: [{ id: 1, bedTypeCode: 'KING', bedTypeName: 'King', displayOrder: 1, status: 'Active' }], totalCount: 1, page: 2, size: 5, pageSize: 5 });
  });

  it('saves room view type payloads', () => {
    const payload = { viewTypeCode: 'SEA', viewTypeName: 'Sea View', displayOrder: 1, status: 'Active' };

    service.createRoomViewType(payload).subscribe(result => expect(result.viewTypeCode).toBe('SEA'));

    const req = http.expectOne('/api/v1/room-view-types');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({ id: 2, ...payload });
  });

  it('uses hotel scoped floor endpoints', () => {
    service.updateFloor('hotel-1', 7, { buildingId: 3, floorCode: 'F1', floorName: 'First', displayOrder: 1 }).subscribe();

    const req = http.expectOne('/api/v1/hotels/hotel-1/floors/7');
    expect(req.request.method).toBe('PUT');
    expect(req.request.body.floorCode).toBe('F1');
    req.flush(null);
  });

  it('uses hotel scoped room type endpoints', () => {
    service.deleteRoomType('hotel-1', 'room-type-1').subscribe();

    const req = http.expectOne('/api/v1/hotels/hotel-1/room-types/room-type-1');
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });

  it('repairs mojibake room type names in room type lists', () => {
    service.listRoomTypes('hotel-1').subscribe(result => {
      expect(result.items[0].roomTypeName).toBe('\u0921\u093f\u0932\u0915\u094d\u0938 \u0930\u0942\u092e');
    });

    const req = http.expectOne('/api/v1/hotels/hotel-1/room-types?page=1&size=8');
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [{
        roomTypeId: 'room-type-1',
        hotelId: 'hotel-1',
        roomTypeCode: 'DLX',
        roomTypeName: '\u00e0\u00a4\u00a1\u00e0\u00a4\u00bf\u00e0\u00a4\u00b2\u00e0\u00a4\u0095\u00e0\u00a5\u008d\u00e0\u00a4\u00b8 \u00e0\u00a4\u00b0\u00e0\u00a5\u0082\u00e0\u00a4\u00ae',
        description: null,
        baseOccupancy: 2,
        maxOccupancy: 3,
        maxAdults: 2,
        maxChildren: 1,
        baseRate: 9800,
        displayOrder: 1,
        status: 'Active',
      }],
      totalCount: 1,
      page: 1,
      size: 8,
      pageSize: 8,
    });
  });

  it('uses hotel scoped room endpoints with status filters', () => {
    service.listRooms('hotel-1', { page: 1, size: 20, occupancyStatus: 'Vacant', isAvailableForBooking: true }).subscribe(result => {
      expect(result.items[0].roomNumber).toBe('101');
    });

    const req = http.expectOne('/api/v1/hotels/hotel-1/rooms?page=1&size=20&occupancyStatus=Vacant&isAvailableForBooking=true');
    expect(req.request.method).toBe('GET');
    req.flush({
      items: [{ roomId: 'room-1', hotelId: 'hotel-1', hotelName: 'Test Hotel', buildingId: 1, buildingName: 'Main', floorId: 1, floorName: 'First', roomTypeId: 'type-1', roomTypeName: 'Deluxe', roomNumber: '101', smokingAllowed: false, extraBedAllowed: false, maxExtraBeds: 0, occupancyStatus: 'Vacant', housekeepingStatus: 'Clean', maintenanceStatus: 'None', operationalStatus: 'Active', isAvailableForBooking: true, isFeatured: false, displayOrder: 1 }],
      totalCount: 1,
      page: 1,
      size: 20,
      pageSize: 20,
    });
  });

  it('gets a room by id from the primary room endpoint', () => {
    service.getRoom('room-1').subscribe(result => expect(result.roomNumber).toBe('101'));

    const req = http.expectOne('/api/v1/rooms/room-1');
    expect(req.request.method).toBe('GET');
    req.flush({ roomId: 'room-1', hotelId: 'hotel-1', hotelName: 'Test Hotel', buildingId: 1, buildingName: 'Main', floorId: 1, floorName: 'First', roomTypeId: 'type-1', roomTypeName: 'Deluxe', roomNumber: '101', smokingAllowed: false, extraBedAllowed: false, maxExtraBeds: 0, occupancyStatus: 'Vacant', housekeepingStatus: 'Clean', maintenanceStatus: 'None', operationalStatus: 'Active', isAvailableForBooking: true, isFeatured: false, displayOrder: 1 });
  });

  it('uses hotel scoped bulk preview and create endpoints', () => {
    const payload = {
      hotelId: 'hotel-1',
      buildingId: 1,
      floorId: 2,
      roomTypeId: 'type-1',
      startNumber: 201,
      endNumber: 202,
      numberPadding: 0,
      smokingAllowed: false,
      extraBedAllowed: false,
      maxExtraBeds: 0,
      occupancyStatus: 'Vacant',
      housekeepingStatus: 'Clean',
      maintenanceStatus: 'None',
      operationalStatus: 'Active',
      isAvailableForBooking: true,
      isFeatured: false,
      displayOrderStart: 1,
    };

    service.previewBulkRooms('hotel-1', payload).subscribe(result => expect(result.successCount).toBe(2));
    const preview = http.expectOne('/api/v1/hotels/hotel-1/rooms/bulk-preview');
    expect(preview.request.method).toBe('POST');
    preview.flush({ batchId: 'batch-1', successCount: 2, failedCount: 0, rows: [] });

    service.bulkCreateRooms('hotel-1', payload).subscribe(result => expect(result.createdCount).toBe(2));
    const create = http.expectOne('/api/v1/hotels/hotel-1/rooms/bulk-create');
    expect(create.request.method).toBe('POST');
    create.flush({ requestedCount: 2, createdCount: 2, skippedCount: 0, createdRooms: [], skippedRooms: [] });
  });

  it('uses room import template, validate, and commit endpoints', () => {
    service.getRoomImportTemplate().subscribe(result => expect(result).toContain('HotelCode'));
    const template = http.expectOne('/api/v1/rooms/import-template');
    expect(template.request.method).toBe('GET');
    template.flush('HotelCode,RoomNumber');

    service.validateRoomImport({ fileName: 'rooms.csv', content: 'HotelCode,RoomNumber' }).subscribe(result => expect(result.batchId).toBe('batch-1'));
    const validate = http.expectOne('/api/v1/rooms/import/validate');
    expect(validate.request.method).toBe('POST');
    validate.flush({ batchId: 'batch-1', totalRows: 1, successCount: 1, failedCount: 0, rows: [] });

    service.commitRoomImport('batch-1').subscribe(result => expect(result.createdCount).toBe(1));
    const commit = http.expectOne('/api/v1/rooms/import/batch-1/commit');
    expect(commit.request.method).toBe('POST');
    commit.flush({ batchId: 'batch-1', createdCount: 1, failedCount: 0, rows: [] });
  });

  it('loads room reports with shared report filters', () => {
    service.getRoomListReport({
      hotelId: 'hotel-1',
      page: 2,
      size: 25,
      search: ' 101 ',
      occupancyStatus: 'Vacant',
    }).subscribe(result => expect(result.items[0].roomNumber).toBe('101'));

    const list = http.expectOne('/api/v1/room-reports/room-list?page=2&size=25&search=101&hotelId=hotel-1&occupancyStatus=Vacant');
    expect(list.request.method).toBe('GET');
    list.flush({
      items: [{ roomId: 'room-1', hotelId: 'hotel-1', hotelName: 'Test Hotel', buildingId: 1, buildingName: 'Main', floorId: 1, floorName: 'First', roomTypeId: 'type-1', roomTypeName: 'Deluxe', roomNumber: '101', occupancyStatus: 'Vacant', housekeepingStatus: 'Clean', maintenanceStatus: 'None', operationalStatus: 'Active', isAvailableForBooking: true }],
      totalCount: 1,
      page: 2,
      size: 25,
      pageSize: 25,
    });

    service.getRoomMaintenanceHistoryReport({ hotelId: 'hotel-1', fromDate: '2026-05-01', toDate: '2026-05-31' })
      .subscribe(result => expect(result.items[0].newMaintenanceStatus).toBe('OutOfOrder'));

    const history = http.expectOne('/api/v1/room-reports/maintenance-history?page=1&size=8&hotelId=hotel-1&fromDate=2026-05-01&toDate=2026-05-31');
    expect(history.request.method).toBe('GET');
    history.flush({
      items: [{ id: 'history-1', roomId: 'room-1', roomNumber: '101', hotelId: 'hotel-1', hotelName: 'Test Hotel', previousMaintenanceStatus: 'None', newMaintenanceStatus: 'OutOfOrder', reason: 'Repair', createdOnUtc: '2026-05-31T00:00:00Z' }],
      totalCount: 1,
      page: 1,
      size: 8,
      pageSize: 8,
    });
  });
});
