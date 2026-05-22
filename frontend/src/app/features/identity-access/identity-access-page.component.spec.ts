import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { IdentityAccessService } from '../../core/services/identity-access.service';
import { IdentityAccessPageComponent } from './identity-access-page.component';

describe('IdentityAccessPageComponent', () => {
  let fixture: ComponentFixture<IdentityAccessPageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = {
      listUsers: vi.fn((query: { pageNumber?: number; pageSize?: number } = {}) => of({
        items: [{ userId: 'user-1', fullName: 'Admin User', email: 'admin@example.com', userType: 'SuperAdmin', status: 'Active' }],
        totalCount: 1,
        pageNumber: query.pageNumber ?? 1,
        pageSize: query.pageSize ?? 50,
      })),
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

    expect(text).toContain('Users & Security');
    expect(text).toContain('Admin User');
    expect(text).toContain('Users');
    expect(service['listUsers']).toHaveBeenCalled();
    expect(service['listRoles']).toHaveBeenCalled();
    expect(service['listPermissions']).toHaveBeenCalled();
    expect(service['listMenus']).toHaveBeenCalled();
  });

  it('sorts users by selected user columns', () => {
    const component = fixture.componentInstance;

    component.users.set([
      { userId: 'user-2', fullName: 'Zulu Owner', email: 'zulu@example.com', userType: 'Owner', status: 'Locked', lastLoginOnUtc: '2026-05-18T09:00:00Z' },
      { userId: 'user-3', fullName: 'Alpha Staff', email: 'alpha@example.com', userType: 'Staff', status: 'Active', lastLoginOnUtc: '2026-05-22T09:00:00Z' },
    ]);

    expect(component.sortedUsers().map(user => user.fullName)).toEqual(['Alpha Staff', 'Zulu Owner']);

    component.setUserSort('lastLogin');
    expect(component.sortedUsers().map(user => user.fullName)).toEqual(['Zulu Owner', 'Alpha Staff']);

    component.setUserSort('lastLogin');
    expect(component.sortedUsers().map(user => user.fullName)).toEqual(['Alpha Staff', 'Zulu Owner']);
  });

  it('switches to customer account and session tabs', () => {
    const component = fixture.componentInstance;

    component.setActiveTab('customers');
    expect(service['listCustomerAccounts']).toHaveBeenCalled();

    component.setActiveTab('sessions');
    expect(service['listActiveSessions']).toHaveBeenCalled();
  });

  it('applies user filters and paging to the user list request', () => {
    const component = fixture.componentInstance;

    service['listUsers'].mockClear();
    component.userSearch.set('admin');
    component.userTypeFilter.set('Staff');
    component.userStatusFilter.set('Active');
    component.applyUserFilters();

    expect(service['listUsers']).toHaveBeenLastCalledWith(expect.objectContaining({
      search: 'admin',
      userType: 'Staff',
      status: 'Active',
      pageNumber: 1,
      pageSize: 50,
    }));

    service['listUsers'].mockClear();
    component.userTotal.set(120);
    component.goToUserPage(2);

    expect(service['listUsers']).toHaveBeenLastCalledWith(expect.objectContaining({
      pageNumber: 2,
      pageSize: 50,
    }));

    service['listUsers'].mockClear();
    component.changeUserPageSize(25);

    expect(service['listUsers']).toHaveBeenLastCalledWith(expect.objectContaining({
      pageNumber: 1,
      pageSize: 25,
    }));

    service['listUsers'].mockClear();
    component.resetUserFilters();

    expect(component.userSearch()).toBe('');
    expect(component.userTypeFilter()).toBe('');
    expect(component.userStatusFilter()).toBe('');
    expect(service['listUsers']).toHaveBeenLastCalledWith(expect.objectContaining({
      search: '',
      userType: '',
      status: '',
      pageNumber: 1,
      pageSize: 25,
    }));
  });
});
