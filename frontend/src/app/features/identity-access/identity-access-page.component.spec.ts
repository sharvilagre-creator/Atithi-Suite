import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { IdentityAccessService } from '../../core/services/identity-access.service';
import { IdentityAccessPageComponent } from './identity-access-page.component';

describe('IdentityAccessPageComponent', () => {
  let fixture: ComponentFixture<IdentityAccessPageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = {
      listUsers: vi.fn(() => of({ items: [{ userId: 'user-1', fullName: 'Admin User', email: 'admin@example.com', userType: 'SuperAdmin', status: 'Active' }], totalCount: 1, pageNumber: 1, pageSize: 50 })),
      listRoles: vi.fn(() => of([{ roleId: 1, roleCode: 'SUPER_ADMIN', roleName: 'Admin', isSystemRole: true, status: 'Active', userCount: 1, permissionCount: 2 }])),
      listPermissions: vi.fn(() => of([{ permissionId: 'permission-1', permissionCode: 'user.view', permissionName: 'View Users', moduleName: 'Security', displayOrder: 1, status: 'Active', canAccess: true }])),
      listMenus: vi.fn(() => of([{ menuId: 'menu-1', menuCode: 'USER_SECURITY', menuName: 'User & Security', displayOrder: 1, canView: true, canAdd: false, canEdit: false, canDelete: false, canApprove: false, canExport: false, children: [] }])),
      getRolePermissions: vi.fn(() => of([])),
      getRoleMenus: vi.fn(() => of([])),
      getHotelAccess: vi.fn(() => of([])),
      listCustomerAccounts: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
      listLoginActivity: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
      listActiveSessions: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
      listAuditLogs: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
    };

    await TestBed.configureTestingModule({
      imports: [IdentityAccessPageComponent],
      providers: [{ provide: IdentityAccessService, useValue: service }],
    }).compileComponents();

    fixture = TestBed.createComponent(IdentityAccessPageComponent);
    fixture.detectChanges();
  });

  it('loads summary counts and user rows on init', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('USER & SECURITY');
    expect(text).toContain('Admin User');
    expect(text).toContain('Users');
    expect(service['listUsers']).toHaveBeenCalled();
    expect(service['listRoles']).toHaveBeenCalled();
    expect(service['listPermissions']).toHaveBeenCalled();
    expect(service['listMenus']).toHaveBeenCalled();
  });

  it('switches to customer account and session tabs', () => {
    const component = fixture.componentInstance;

    component.setActiveTab('customers');
    expect(service['listCustomerAccounts']).toHaveBeenCalled();

    component.setActiveTab('sessions');
    expect(service['listActiveSessions']).toHaveBeenCalled();
  });
});
