import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RoomStatusService } from './room-status.service';

describe('RoomStatusService', () => {
  let service: RoomStatusService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [RoomStatusService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RoomStatusService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('updates a single room status', () => {
    service.updateRoomStatus('room-1', {
      housekeepingStatus: 'Dirty',
      reason: 'Checkout cleaning',
      allowDirtyOverride: false,
    }).subscribe(result => expect(result.housekeepingStatus).toBe('Dirty'));

    const req = http.expectOne('/api/v1/rooms/room-1/status');
    expect(req.request.method).toBe('POST');
    expect(req.request.body.reason).toBe('Checkout cleaning');
    req.flush({
      roomId: 'room-1',
      hotelId: 'hotel-1',
      roomNumber: '101',
      occupancyStatus: 'Vacant',
      housekeepingStatus: 'Dirty',
      maintenanceStatus: 'None',
      operationalStatus: 'Active',
      isAvailableForBooking: true,
      isAssignmentEligible: false,
      assignmentEligibilityReason: 'Dirty rooms require manager override.',
    });
  });

  it('loads status history with paging', () => {
    service.getStatusHistory('room-1', { page: 2, size: 25 }).subscribe(result => expect(result.totalCount).toBe(1));

    const req = http.expectOne('/api/v1/rooms/room-1/status-history?pageNumber=2&pageSize=25');
    expect(req.request.method).toBe('GET');
    req.flush({ roomId: 'room-1', items: [], totalCount: 1, page: 2, size: 25, pageSize: 25 });
  });

  it('checks assignment eligibility', () => {
    service.checkAssignmentEligibility('room-1', { allowDirtyOverride: true }).subscribe(result => expect(result.canAssign).toBe(true));

    const req = http.expectOne('/api/v1/rooms/room-1/assignment-eligibility');
    expect(req.request.method).toBe('POST');
    expect(req.request.body.allowDirtyOverride).toBe(true);
    req.flush({ canAssign: true, reason: 'Dirty room override approved.', requiresManagerOverride: false });
  });
});
