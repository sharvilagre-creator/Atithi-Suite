import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { IdentityAccessService } from '../../core/services/identity-access.service';
import { ListPreferencesService } from '../../core/services/list-preferences.service';
import { TranslationService } from '../../core/services/translation.service';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { IdentityAccessPageComponent } from './identity-access-page.component';

describe('IdentityAccessPageComponent', () => {
  let fixture: ComponentFixture<IdentityAccessPageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;
  let translations: Record<string, string>;
  let activeLanguage: 'en-IN' | 'mr-IN';
  let authCurrentUser: ReturnType<typeof signal<any>>;
  let listPreferences: ListPreferencesService;

  beforeEach(async () => {
    localStorage.clear();
    translations = {};
    activeLanguage = 'en-IN';

    const renderTranslation = (key: string | undefined, fallback: string, params?: Record<string, string | number>) => {
      const template = key ? translations[key] ?? fallback : fallback;
      return params
        ? Object.entries(params).reduce((message, [name, value]) => message.replaceAll(`{${name}}`, String(value)), template)
        : template;
    };

    service = {
      listUsers: vi.fn((query: { pageNumber?: number; pageSize?: number; excludeUserType?: string } = {}) => of({
        items: [{ userId: 'user-1', fullName: 'Admin User', email: 'admin@example.com', userType: 'SuperAdmin', status: 'Active' }],
        totalCount: 1,
        pageNumber: query.pageNumber ?? 1,
        pageSize: query.pageSize ?? 50,
      })),
      listRoles: vi.fn(() => of([{ roleId: 1, roleCode: 'SUPER_ADMIN', roleName: 'Admin', isSystemRole: true, status: 'Active', securityRank: 1000, userCount: 1, permissionCount: 2 }])),
      listPermissions: vi.fn(() => of([{ permissionId: 'permission-1', permissionCode: 'user.view', permissionName: 'View Users', moduleName: 'Security', displayOrder: 1, status: 'Active', canAccess: true }])),
      listMenus: vi.fn(() => of([{ menuId: 'menu-1', menuCode: 'USER_SECURITY', menuName: 'User & Security', displayOrder: 1, canView: true, canAdd: false, canEdit: false, canDelete: false, canApprove: false, canExport: false, children: [] }])),
      getRolePermissions: vi.fn(() => of([])),
      getRoleMenus: vi.fn(() => of([])),
      getHotelAccess: vi.fn(() => of([])),
      setHotelAccess: vi.fn(() => of(undefined)),
      createUser: vi.fn(() => of({ userId: 'user-new' })),
      updateUser: vi.fn(() => of(undefined)),
      listCustomerAccounts: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
      listLoginActivity: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
      listActiveSessions: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
      listAuditLogs: vi.fn(() => of({ items: [], totalCount: 0, pageNumber: 1, pageSize: 50 })),
    };
    authCurrentUser = signal({
      userId: 'admin-user',
      name: 'Admin User',
      role: 'Admin',
      roles: ['Admin'],
      roleCodes: ['SUPER_ADMIN'],
      userType: 'SuperAdmin',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'token',
    });

    await TestBed.configureTestingModule({
      imports: [IdentityAccessPageComponent],
      providers: [
        {
          provide: AuthService,
          useValue: {
            currentUser: authCurrentUser,
            hasAnyPermission: vi.fn(() => true),
          },
        },
        { provide: IdentityAccessService, useValue: service },
        {
          provide: TranslationService,
          useValue: {
            activeLanguage: vi.fn(() => activeLanguage),
            translate: vi.fn((key: string, params?: Record<string, string | number>) => renderTranslation(key, key, params)),
            translateOrDefault: vi.fn((key: string | undefined, fallback: string, params?: Record<string, string | number>) =>
              renderTranslation(key, fallback, params)
            ),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(IdentityAccessPageComponent);
    listPreferences = TestBed.inject(ListPreferencesService);
    fixture.detectChanges();
  });

  it('loads summary counts and user rows on init', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Users & Security');
    expect(text).toContain('Admin User');
    expect(text).toContain('Users');
    expect(fixture.nativeElement.querySelector('.identity-tabs')).toBeNull();
    expect(shellTabStrip.tabs().map(tab => tab.label)).toEqual([
      'Users',
      'Roles & Permissions',
      'Hotel Access',
      'Staff Profiles',
      'Sessions',
      'Audit Logs',
    ]);
    expect(service['listUsers']).toHaveBeenCalled();
    expect(service['listRoles']).toHaveBeenCalled();
    expect(service['listPermissions']).toHaveBeenCalled();
    expect(service['listMenus']).toHaveBeenCalled();
  });

  it('hides equal-or-higher user types for non-super-admin actors', () => {
    authCurrentUser.set({
      userId: 'hotel-admin-user',
      name: 'Hotel Admin',
      role: 'Admin',
      roles: ['Hotel Admin'],
      roleCodes: ['HOTEL_ADMIN'],
      userType: 'HotelAdmin',
      permissions: [],
      hotels: [],
      menus: [],
      accessToken: 'token',
    });
    fixture.detectChanges();

    expect(fixture.componentInstance.availableUserTypes()).toEqual(['Manager', 'Staff', 'Customer']);
  });

  it('renders identity access labels from Marathi translations', () => {
    activeLanguage = 'mr-IN';
    translations = {
      'identity.title': 'यूजर आणि सुरक्षा',
      'identity.subtitle': 'ओळख, भूमिका, परवानग्या, मेनू, हॉटेल प्रवेश, सत्रे आणि ऑडिट नियंत्रणे.',
      'identity.metric.activeUsers': 'सक्रिय यूजर्स',
      'identity.metric.lockedUsers': 'लॉक केलेले यूजर्स',
      'identity.metric.failedLoginsToday': 'आजचे अयशस्वी लॉगिन',
      'identity.metric.activeSessions': 'सक्रिय सत्रे',
      'identity.tab.users': 'यूजर्स',
      'identity.tab.rolesPermissions': 'भूमिका आणि परवानग्या',
      'identity.tab.hotelAccess': 'हॉटेल प्रवेश',
      'identity.tab.sessions': 'सत्रे',
      'identity.tab.auditLogs': 'ऑडिट लॉग',
      'identity.users.export': 'निर्यात',
      'common.search': 'शोधा',
    };

    fixture.destroy();
    fixture = TestBed.createComponent(IdentityAccessPageComponent);
    fixture.detectChanges();
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('यूजर आणि सुरक्षा');
    expect(text).toContain('सक्रिय यूजर्स');
    expect(shellTabStrip.tabs().map(tab => tab.label)).toContain('भूमिका आणि परवानग्या');
    expect(text).toContain('निर्यात');
    expect(text).toContain('शोधा');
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
  }, 10000);

  it('switches to customer account and session tabs', () => {
    const component = fixture.componentInstance;

    component.setActiveTab('customers');
    expect(service['listCustomerAccounts']).toHaveBeenCalled();

    component.setActiveTab('sessions');
    expect(service['listActiveSessions']).toHaveBeenCalled();
  });

  it('keeps customer accounts tab user actions available', () => {
    const component = fixture.componentInstance;

    service['listCustomerAccounts'].mockReturnValueOnce(of({
      items: [
        {
          customerAccountId: 'customer-account-1',
          userId: 'customer-user-1',
          fullName: 'Customer One',
          userName: 'customer.one',
          userType: 'Customer',
          userEmail: 'linked.customer@example.com',
          userMobileNumber: '8888888888',
          hasLinkedUser: true,
          mobileNumber: '9999999999',
          email: 'customer@example.com',
          isMobileVerified: true,
          isEmailVerified: true,
          userStatus: 'Active',
          status: 'Active',
          lastLoginOnUtc: '2026-05-22T09:00:00Z',
          createdOnUtc: '2026-05-01T09:00:00Z',
          roles: 'Customer',
        },
      ],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 25,
    }));

    service['listUsers'].mockClear();
    component.setActiveTab('customers');
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Customer One');
    expect(text).toContain('customer.one');
    expect(text).toContain('Edit');
    expect(text).toContain('More');
    expect(service['listUsers']).not.toHaveBeenCalled();

    component.roles.set([
      { roleId: 9, roleCode: 'CUSTOMER', roleName: 'Customer', isSystemRole: true, status: 'Active', securityRank: 0, userCount: 1, permissionCount: 1 },
    ]);
    component.openCustomerEditor(component.customerAccounts()[0]);
    fixture.detectChanges();

    expect(component.userEditorOpen()).toBe(true);
    expect(component.editingCustomerUser()).toBe(true);
    expect(component.userDraft.userType).toBe('Customer');
    expect(component.userDraft.email).toBe('linked.customer@example.com');
    expect(component.userDraft.mobileNumber).toBe('8888888888');
    expect(component.userDraft.roleIds).toEqual([9]);
    expect((fixture.nativeElement.textContent as string)).toContain('Edit Customer User');
  });

  it('hides customer account actions when the linked user is missing', () => {
    const component = fixture.componentInstance;

    service['listCustomerAccounts'].mockReturnValueOnce(of({
      items: [
        {
          customerAccountId: 'customer-account-1',
          userId: null,
          fullName: 'Deleted Customer User',
          userName: null,
          userType: 'Customer',
          hasLinkedUser: false,
          mobileNumber: '9999999999',
          email: null,
          isMobileVerified: true,
          isEmailVerified: false,
          userStatus: null,
          status: 'Active',
          createdOnUtc: '2026-05-01T09:00:00Z',
        },
      ],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 25,
    }));

    component.setActiveTab('customers');
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Deleted Customer User');
    expect(text).toContain('No linked user');
    expect(component.customerSecurityUser(component.customerAccounts()[0])).toBeNull();
  });

  it('loads menu permissions when roles arrive after opening the menu permissions tab', () => {
    const component = fixture.componentInstance;

    component.roles.set([]);
    component.menuPermissionRoleId.set(null);
    service['getRoleMenus'].mockClear();

    component.setActiveTab('menu-permissions');
    expect(service['getRoleMenus']).not.toHaveBeenCalled();

    component.loadRoles();

    expect(component.menuPermissionRoleId()).toBe(1);
    expect(service['getRoleMenus']).toHaveBeenCalledWith(1);
  });

  it('renders menu permission rows even when the stored page number is out of range', () => {
    const component = fixture.componentInstance;

    component.roleMenus.set([
      {
        menuId: 'menu-root',
        menuCode: 'USER_SECURITY',
        menuName: 'User & Security',
        displayOrder: 1,
        canView: true,
        canAdd: false,
        canEdit: false,
        canDelete: false,
        canApprove: false,
        canExport: false,
        children: [
          {
            menuId: 'menu-child',
            parentMenuId: 'menu-root',
            menuCode: 'SECURITY_MENU_PERMISSIONS',
            menuName: 'Menu Permissions',
            routePath: '/admin/identity-access',
            displayOrder: 1,
            canView: true,
            canAdd: true,
            canEdit: true,
            canDelete: false,
            canApprove: false,
            canExport: true,
            children: [],
          },
        ],
      },
    ]);
    component.menuPageNumber.set(99);
    component.activeTab.set('menu-permissions');

    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(component.effectiveMenuPageNumber()).toBe(1);
    expect(component.visibleMenuRows().map(row => row.node.menuCode)).toEqual(['SECURITY_MENU_PERMISSIONS', 'USER_SECURITY']);
    expect(text).toContain('Menu Permissions');
    expect(text).toContain('SECURITY_MENU_PERMISSIONS');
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
    expect(service['listUsers']).toHaveBeenLastCalledWith(expect.not.objectContaining({
      excludeUserType: 'Customer',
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

  it('applies saved rows per page when preferences load after init', async () => {
    const component = fixture.componentInstance;

    service['listUsers'].mockClear();
    listPreferences.setRowsPerPage(20);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(component.userPageSize()).toBe(20);
    expect(component.rolePageSize()).toBe(20);
    expect(component.userPageSizeOptions()).toContain(20);
    expect(component.tablePageSizeOptions()).toContain(20);
    expect(service['listUsers']).toHaveBeenLastCalledWith(expect.objectContaining({
      pageNumber: 1,
      pageSize: 20,
    }));
  });

  it('shows customer users in the users tab response', () => {
    const component = fixture.componentInstance;

    service['listUsers'].mockReturnValueOnce(of({
      items: [
        { userId: 'staff-1', fullName: 'Staff User', email: 'staff@example.com', userType: 'Staff', status: 'Active' },
        { userId: 'customer-1', fullName: 'Customer User', email: 'customer@example.com', userType: 'Customer', status: 'Active' },
      ],
      totalCount: 2,
      pageNumber: 1,
      pageSize: 50,
    }));

    component.loadUsers(1);
    fixture.detectChanges();

    expect(component.users().map(user => user.userId)).toEqual(['staff-1', 'customer-1']);
    expect(component.userTotal()).toBe(2);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Staff User');
    expect(text).toContain('Customer User');
  });

  it('opens the customer editor from a customer row in the users tab', () => {
    const component = fixture.componentInstance;

    component.roles.set([
      { roleId: 9, roleCode: 'CUSTOMER', roleName: 'Customer', isSystemRole: true, status: 'Active', securityRank: 0, userCount: 1, permissionCount: 1 },
    ]);
    component.activeTab.set('users');
    component.openUserEditor({
      userId: 'customer-1',
      fullName: 'Customer User',
      userName: 'customer.user',
      email: 'customer@example.com',
      userType: 'Customer',
      status: 'Active',
      roles: 'Customer',
    });
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(component.userEditorOpen()).toBe(true);
    expect(component.editingCustomerUser()).toBe(true);
    expect(component.userDraft.roleIds).toEqual([9]);
    expect(component.userDraft.email).toBe('customer@example.com');
    expect(text).toContain('Edit Customer User');
  });

  it('keeps hotel access user options independent from the current users page', () => {
    const component = fixture.componentInstance;

    component.users.set([
      { userId: 'customer-1', fullName: 'Customer User', email: 'customer@example.com', userType: 'Customer', status: 'Active' },
    ]);
    component.hotelAccessUserOptions.set([
      { userId: 'staff-1', fullName: 'Staff User', email: 'staff@example.com', userType: 'Staff', status: 'Active' },
    ]);

    expect(component.sortedUsers().map(user => user.fullName)).toEqual(['Customer User']);
    expect(component.hotelAccessUsers().map(user => user.fullName)).toEqual(['Staff User']);
  });

  it('loads hotel access after late staff user option selection', () => {
    const component = fixture.componentInstance;

    service['getHotelAccess'].mockClear();
    service['listUsers'].mockReturnValueOnce(of({
      items: [
        { userId: 'staff-1', fullName: 'Staff User', email: 'staff@example.com', userType: 'Staff', status: 'Active' },
      ],
      totalCount: 1,
      pageNumber: 1,
      pageSize: 5000,
    }));

    component.hotelAccessUserId.set('');
    component.activeTab.set('hotel-access');
    component.loadHotelAccessUserOptions();

    expect(component.hotelAccessUserId()).toBe('staff-1');
    expect(service['getHotelAccess']).toHaveBeenCalledWith('staff-1');
  });

  it('shows a friendly duplicate email message when user creation returns a database key error', () => {
    const component = fixture.componentInstance;

    service['createUser'].mockReturnValueOnce(throwError(() => ({
      error: {
        message: "Violation of UNIQUE KEY constraint 'UQ_Users_Email'. Cannot insert duplicate key in object 'dbo.Users'. The duplicate key value is (sharvil@example.com).",
      },
    })));

    component.openUserEditor();
    component.userDraft.fullName = 'Sharvil Agre';
    component.userDraft.userName = 'sharvil';
    component.userDraft.email = 'sharvil@example.com';
    component.userDraft.password = 'StrongPass123';
    component.saveUser();

    expect(component.error()).toBe('A user with this email address already exists. Use another email or edit the existing user.');
  });

  it('renders only server-scoped roles in the role table and user role picker', () => {
    const component = fixture.componentInstance;

    component.users.set([]);

    component.setActiveTab('roles');
    component.roles.set([
      { roleId: 5, roleCode: 'FRONT_DESK', roleName: 'Front Desk', isSystemRole: true, status: 'Active', securityRank: 500, userCount: 3, permissionCount: 19 },
    ]);
    fixture.detectChanges();

    let text = fixture.nativeElement.textContent as string;
    expect(text).toContain('FRONT_DESK');
    expect(text).toContain('500');
    expect(text).not.toContain('SUPER_ADMIN');

    component.setActiveTab('users');
    component.roles.set([
      { roleId: 5, roleCode: 'FRONT_DESK', roleName: 'Front Desk', isSystemRole: true, status: 'Active', securityRank: 500, userCount: 3, permissionCount: 19 },
    ]);
    component.openUserEditor();
    fixture.detectChanges();

    text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Front Desk');
    expect(text).not.toContain('SUPER_ADMIN');
  });

  it('keeps the hotel access tab focused on access and primary controls', () => {
    const component = fixture.componentInstance;

    component.hotelAccessUserId.set('user-1');
    component.hotelAccess.set([
      {
        hotelId: 'hotel-1',
        hotelName: 'Sunshine Grand Hotel',
        employeeId: 'EMP-001',
        departmentId: 'department-1',
        departmentName: 'Operations',
        designation: 'Hotel Admin',
        canAccessHotel: true,
        isPrimaryHotel: true,
        status: 'Active',
      },
    ]);
    component.activeTab.set('hotel-access');

    fixture.detectChanges();

    const table = fixture.nativeElement.querySelector('.identity-hotel-grid') as HTMLElement;
    const text = table.textContent ?? '';

    expect(text).toContain('Hotel');
    expect(text).toContain('Access');
    expect(text).toContain('Primary');
    expect(text).not.toContain('Employee Id');
    expect(text).not.toContain('Department');
    expect(text).not.toContain('Designation');
  });

  it('moves staff metadata to staff profiles and saves it without changing hotel access flags', () => {
    const component = fixture.componentInstance;

    component.hotelAccessUserId.set('user-1');
    component.hotelAccess.set([
      {
        hotelId: 'hotel-1',
        hotelName: 'Sunshine Grand Hotel',
        departmentId: 'department-1',
        departmentName: 'Operations',
        canAccessHotel: true,
        isPrimaryHotel: true,
        status: 'Active',
      },
      {
        hotelId: 'hotel-2',
        hotelName: 'Blocked Hotel',
        employeeId: 'OLD-002',
        departmentId: 'department-2',
        departmentName: 'Finance',
        designation: 'Accountant',
        canAccessHotel: false,
        isPrimaryHotel: false,
        status: 'Inactive',
      },
    ]);
    component.activeTab.set('staff-profiles');

    fixture.detectChanges();

    const table = fixture.nativeElement.querySelector('.identity-staff-profile-grid') as HTMLElement;
    const text = table.textContent ?? '';

    expect(text).toContain('Employee Id');
    expect(text).toContain('Department');
    expect(text).toContain('Designation');
    expect(text).toContain('Sunshine Grand Hotel');
    expect(text).toContain('Operations');
    expect(text).not.toContain('Blocked Hotel');

    component.updateStaffProfileField('hotel-1', 'employeeId', 'EMP-001');
    component.updateStaffProfileField('hotel-1', 'designation', 'Hotel Admin');
    component.saveStaffProfiles();

    expect(service['setHotelAccess']).toHaveBeenCalledWith('user-1', {
      hotels: [
        {
          hotelId: 'hotel-1',
          employeeId: 'EMP-001',
          departmentId: 'department-1',
          designation: 'Hotel Admin',
          canAccessHotel: true,
          isPrimaryHotel: true,
        },
        {
          hotelId: 'hotel-2',
          employeeId: 'OLD-002',
          departmentId: 'department-2',
          designation: 'Accountant',
          canAccessHotel: false,
          isPrimaryHotel: false,
        },
      ],
    });
  });
});
