import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { IdentityAccessService } from './identity-access.service';

describe('IdentityAccessService', () => {
  let service: IdentityAccessService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [IdentityAccessService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(IdentityAccessService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists users with security filters', () => {
    service.listUsers({ search: 'front', userType: 'Staff', status: 'Active', pageNumber: 2, pageSize: 10 }).subscribe(result => {
      expect(result.totalCount).toBe(1);
    });

    const req = http.expectOne('/api/v1/security/users?search=front&userType=Staff&status=Active&pageNumber=2&pageSize=10');
    expect(req.request.method).toBe('GET');
    req.flush({ items: [], totalCount: 1, pageNumber: 2, pageSize: 10 });
  });

  it('saves role permission and menu permission mappings', () => {
    service.setRolePermissions(5, { permissions: [{ permissionId: 'permission-1', canAccess: true }] }).subscribe();
    const permissionReq = http.expectOne('/api/v1/security/roles/5/permissions');
    expect(permissionReq.request.method).toBe('PUT');
    expect(permissionReq.request.body.permissions[0].permissionId).toBe('permission-1');
    permissionReq.flush(null);

    service.setRoleMenus(5, { menus: [{ menuId: 'menu-1', canView: true, canAdd: false, canEdit: false, canDelete: false, canApprove: false, canExport: true }] }).subscribe();
    const menuReq = http.expectOne('/api/v1/security/roles/5/menus');
    expect(menuReq.request.method).toBe('PUT');
    expect(menuReq.request.body.menus[0].canExport).toBe(true);
    menuReq.flush(null);
  });

  it('uses hotel access and session endpoints', () => {
    service.setHotelAccess('user-1', {
      hotels: [{ hotelId: 'hotel-1', canAccessHotel: true, isPrimaryHotel: true }],
    }).subscribe();
    const accessReq = http.expectOne('/api/v1/security/users/user-1/hotel-access');
    expect(accessReq.request.method).toBe('PUT');
    accessReq.flush(null);

    service.revokeSession('session-1', 'Manual review').subscribe();
    const revokeReq = http.expectOne('/api/v1/security/sessions/session-1/revoke');
    expect(revokeReq.request.method).toBe('POST');
    expect(revokeReq.request.body.reason).toBe('Manual review');
    revokeReq.flush(null);
  });
});
