import { ComponentFixture, TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { IdentityAccessService } from '../../core/services/identity-access.service';
import { TranslationService } from '../../core/services/translation.service';
import { IdentityAccessPageComponent } from './identity-access-page.component';

describe('IdentityAccessPageComponent', () => {
  let fixture: ComponentFixture<IdentityAccessPageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;
  let translations: Record<string, string>;
  let activeLanguage: 'en-IN' | 'mr-IN';
  let authCurrentUser: ReturnType<typeof signal<any>>;

  beforeEach(async () => {
    translations = {};
    activeLanguage = 'en-IN';

    const renderTranslation = (key: string | undefined, fallback: string, params?: Record<string, string | number>) => {
      const template = key ? translations[key] ?? fallback : fallback;
      return params
        ? Object.entries(params).reduce((message, [name, value]) => message.replaceAll(`{${name}}`, String(value)), template)
        : template;
    };

    service = {
      listUsers: vi.fn((query: { pageNumber?: number; pageSize?: number } = {}) => of({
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

    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('यूजर आणि सुरक्षा');
    expect(text).toContain('सक्रिय यूजर्स');
    expect(text).toContain('भूमिका आणि परवानग्या');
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
});
