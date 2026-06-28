import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HousekeepingMaintenanceService } from './housekeeping-maintenance.service';

describe('HousekeepingMaintenanceService', () => {
  let service: HousekeepingMaintenanceService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(HousekeepingMaintenanceService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads dashboard and tasks with trimmed query parameters', () => {
    service.dashboard('hotel-1', { housekeepingStatus: ' Dirty ', maintenanceStatus: 'None', date: '2026-05-14' }).subscribe();
    service.tasks('hotel-1', { taskStatus: ' Pending ', search: ' 101 ', overdueOnly: true, pageNumber: 2 }).subscribe();
    service.staffWorkload('hotel-1', { date: '2026-05-14' }).subscribe();

    const dashboard = http.expectOne(req =>
      req.url === '/api/v1/hotels/hotel-1/housekeeping/dashboard' &&
      req.params.get('housekeepingStatus') === 'Dirty' &&
      req.params.get('date') === '2026-05-14'
    );
    expect(dashboard.request.method).toBe('GET');
    dashboard.flush({ hotelId: 'hotel-1', date: '2026-05-14', summary: {}, items: [] });

    const tasks = http.expectOne(req =>
      req.url === '/api/v1/hotels/hotel-1/housekeeping/tasks' &&
      req.params.get('taskStatus') === 'Pending' &&
      req.params.get('search') === '101' &&
      req.params.get('overdueOnly') === 'true' &&
      req.params.get('pageNumber') === '2'
    );
    expect(tasks.request.method).toBe('GET');
    tasks.flush({ hotelId: 'hotel-1', items: [], totalCount: 0, pageNumber: 2, pageSize: 50 });

    const workload = http.expectOne(req =>
      req.url === '/api/v1/hotels/hotel-1/housekeeping/staff-workload' &&
      req.params.get('date') === '2026-05-14'
    );
    expect(workload.request.method).toBe('GET');
    workload.flush({ hotelId: 'hotel-1', date: '2026-05-14', items: [] });
  });

  it('posts housekeeping action payloads with row versions', () => {
    service.createTask({
      hotelId: 'hotel-1',
      roomId: 'room-1',
      taskType: ' ManualCleaning ',
      priority: ' Normal ',
      remarks: ' special request ',
    }).subscribe();
    service.assignTask('task-1', { assignedTo: 'user-1', taskRowVersion: 'AAAA', remarks: ' morning ' }).subscribe();
    service.failInspection('task-1', { taskRowVersion: 'BBBB', failureReason: ' Dust ', createReCleaningTask: true, reCleaningAssignedTo: 'user-1' }).subscribe();

    const create = http.expectOne('/api/v1/housekeeping/tasks');
    expect(create.request.method).toBe('POST');
    expect(create.request.body.taskType).toBe('ManualCleaning');
    expect(create.request.body.remarks).toBe('special request');
    create.flush({ success: true, message: 'ok', data: {} });

    const assign = http.expectOne('/api/v1/housekeeping/tasks/task-1/assign');
    expect(assign.request.body.taskRowVersion).toBe('AAAA');
    expect(assign.request.body.remarks).toBe('morning');
    assign.flush({ success: true, message: 'ok', data: {} });

    const fail = http.expectOne('/api/v1/housekeeping/tasks/task-1/fail-inspection');
    expect(fail.request.body.failureReason).toBe('Dust');
    expect(fail.request.body.createReCleaningTask).toBe(true);
    expect(fail.request.body.reCleaningAssignedTo).toBe('user-1');
    fail.flush({ success: true, message: 'ok', data: {} });
  });

  it('uses maintenance, block, board, and history routes', () => {
    service.maintenanceRequests('hotel-1', { requestStatus: 'Open' }).subscribe();
    service.createMaintenanceRequest({
      hotelId: 'hotel-1',
      roomId: 'room-1',
      issueType: ' AC ',
      priority: 'High',
      description: ' Not cooling ',
      createRoomBlock: true,
      blockType: 'OutOfOrder',
      fromDate: '2026-05-14',
      toDate: '2026-05-16',
    }).subscribe();
    service.createRoomBlock('room-1', {
      hotelId: 'hotel-1',
      blockType: 'OutOfService',
      reason: ' Deep cleaning ',
      fromDate: '2026-05-14',
      toDate: '2026-05-15',
      roomRowVersion: 'CCCC',
    }).subscribe();
    service.releaseRoomBlock('block-1', { blockRowVersion: 'DDDD', releaseRemarks: ' done ' }).subscribe();
    service.cancelRoomBlock('block-2', { blockRowVersion: 'EEEE', remarks: ' not needed ' }).subscribe();
    service.roomStatusBoard('hotel-1', { operationalStatus: 'Active' }).subscribe();
    service.roomStatusHistory('room-1', { statusCategory: 'HousekeepingStatus' }).subscribe();

    http.expectOne(req =>
      req.url === '/api/v1/hotels/hotel-1/maintenance/requests' &&
      req.params.get('requestStatus') === 'Open'
    ).flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });

    const maintenance = http.expectOne('/api/v1/maintenance/requests');
    expect(maintenance.request.body.issueType).toBe('AC');
    expect(maintenance.request.body.description).toBe('Not cooling');
    maintenance.flush({ success: true, message: 'ok', data: {} });

    const block = http.expectOne('/api/v1/rooms/room-1/blocks');
    expect(block.request.body.reason).toBe('Deep cleaning');
    expect(block.request.body.roomRowVersion).toBe('CCCC');
    block.flush({ success: true, message: 'ok', data: {} });

    const release = http.expectOne('/api/v1/room-blocks/block-1/release');
    expect(release.request.body.blockRowVersion).toBe('DDDD');
    expect(release.request.body.releaseRemarks).toBe('done');
    release.flush({ success: true, message: 'ok', data: {} });

    const cancel = http.expectOne('/api/v1/room-blocks/block-2/cancel');
    expect(cancel.request.body.blockRowVersion).toBe('EEEE');
    expect(cancel.request.body.remarks).toBe('not needed');
    cancel.flush({ success: true, message: 'ok', data: {} });

    http.expectOne(req => req.url === '/api/v1/hotels/hotel-1/housekeeping/room-status-board' && req.params.get('operationalStatus') === 'Active')
      .flush({ hotelId: 'hotel-1', items: [], totalCount: 0 });
    http.expectOne(req => req.url === '/api/v1/rooms/room-1/status-history' && req.params.get('statusCategory') === 'HousekeepingStatus')
      .flush({ roomId: 'room-1', items: [], totalCount: 0 });
  });
});
