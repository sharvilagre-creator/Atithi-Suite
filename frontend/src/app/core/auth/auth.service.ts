import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, Subscription } from 'rxjs';
import { finalize, map, shareReplay, tap } from 'rxjs/operators';
import { unwrapCustomerEnvelope } from '../services/customer-booking-api.service';
import { HotelScopePreferenceService } from '../services/hotel-scope-preference.service';
import { resolveCurrentHotelName } from './hotel-context.util';
import type {
  AuthState,
  LoginRequest,
  StaffMfaVerifyRequest,
  StaffPasswordResetRequest,
  StaffPasswordResetResponse,
  RegisterRequest,
  AuthResponse,
  AuthUser,
  CustomerOtpRequest,
  CustomerOtpResponse,
  CustomerOtpVerifyRequest,
  MeResponse,
  RefreshTokenResponse,
  UserHotel,
} from '../models/auth.model';

type HotelScopeOption = Pick<UserHotel, 'hotelId' | 'hotelName' | 'isPrimaryHotel' | 'canAccessHotel'>;

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly hotelScopePreference = inject(HotelScopePreferenceService);
  private readonly proactiveRefreshSkewMs = 5 * 60 * 1000;
  private readonly activeRefreshWindowMs = 10 * 60 * 1000;
  private hotelScopeIds: string[] = [];
  private hotelScopeOptions: HotelScopeOption[] = [];
  private refreshTimer: ReturnType<typeof setTimeout> | null = null;
  private refreshRequest$: Observable<RefreshTokenResponse> | null = null;
  private proactiveRefreshSubscription: Subscription | null = null;
  private activityListenersRegistered = false;
  private lastActivityAt = Date.now();

  readonly currentUser = signal<AuthState | null>(null);
  readonly isAuthenticated = computed(() => this.currentUser() !== null);
  readonly isOwner = computed(() => this.hasPortalRole('Owner'));
  readonly isAdmin = computed(() => this.hasPortalRole('Admin'));
  readonly isCustomer = computed(() => this.currentUser()?.userType === 'Customer' || this.hasRoleCode('CUSTOMER'));
  readonly accessToken = computed(() => this.currentUser()?.accessToken ?? null);
  readonly currentHotelName = computed(() => resolveCurrentHotelName(this.currentUser()));

  login(body: LoginRequest) {
    return this.http.post<AuthResponse>('/api/v1/auth/staff/login', body, { withCredentials: true }).pipe(
      tap(res => this.setAuthState(res.mfaRequired ? null : this.toAuthState(res)))
    );
  }

  verifyStaffMfa(body: StaffMfaVerifyRequest) {
    return this.http.post<AuthResponse>('/api/v1/auth/staff/mfa/verify', body, { withCredentials: true }).pipe(
      tap(res => this.setAuthState(this.toAuthState(res)))
    );
  }

  requestStaffPasswordReset(body: StaffPasswordResetRequest) {
    return this.http.post<StaffPasswordResetResponse>('/api/v1/auth/staff/forgot-password', body);
  }

  register(body: RegisterRequest) {
    return this.http.post<{ message: string }>('/api/auth/register', body);
  }

  refresh() {
    if (this.refreshRequest$) return this.refreshRequest$;

    const endpoint = this.isCustomer() ? '/api/v1/customer/auth/refresh' : '/api/v1/auth/staff/refresh';
    this.refreshRequest$ = this.http.post<RefreshTokenResponse>(endpoint, {}, { withCredentials: true }).pipe(
      map(unwrapCustomerEnvelope),
      tap(res => this.setAuthState(this.mergeAuthState(this.currentUser(), res))),
      finalize(() => this.refreshRequest$ = null),
      shareReplay({ bufferSize: 1, refCount: false })
    );

    return this.refreshRequest$;
  }

  logout() {
    const isCustomerSession = this.isCustomer();
    const endpoint = isCustomerSession ? '/api/v1/customer/auth/logout' : '/api/v1/auth/staff/logout';
    const loginRoute = isCustomerSession ? '/auth/login' : '/auth/admin-login';

    return this.http.post<void>(endpoint, {}, { withCredentials: true }).pipe(
      tap(() => {
        this.setAuthState(null);
        this.router.navigate([loginRoute]);
      })
    );
  }

  clearSession() {
    this.setAuthState(null);
  }

  loadMe() {
    const endpoint = this.isCustomer() ? '/api/v1/customer/me' : '/api/v1/auth/me';
    return this.http.get<MeResponse>(endpoint).pipe(
      map(unwrapCustomerEnvelope),
      tap(res => this.currentUser.update(current => {
        if (!current) return current;
        return this.applyStoredHotelScope(this.preserveSelectedHotelContext(current, this.toAuthState({ accessToken: current.accessToken, user: this.mergeMeUser(res) })));
      }))
    );
  }

  requestCustomerOtp(body: CustomerOtpRequest) {
    return this.http.post<CustomerOtpResponse>('/api/v1/customer/auth/request-otp', body).pipe(map(unwrapCustomerEnvelope));
  }

  verifyCustomerOtp(body: CustomerOtpVerifyRequest) {
    return this.http.post<AuthResponse>('/api/v1/customer/auth/verify-otp', body, { withCredentials: true }).pipe(
      map(unwrapCustomerEnvelope),
      tap(res => this.setAuthState(this.toAuthState(res)))
    );
  }

  defaultAuthenticatedUrl() {
    const user = this.currentUser();

    if (!user) return '/';
    const savedLandingUrl = this.savedDefaultLandingUrl(user.userId);
    if (savedLandingUrl) return savedLandingUrl;
    if (this.hasPortalRole('Owner')) return '/owner/dashboard';
    if (this.isCustomer()) return '/bookings/my';

    const isManagementUser = this.hasAnyRoleCode(['SUPER_ADMIN', 'HOTEL_ADMIN', 'GENERAL_MANAGER', 'OWNER']);
    const hasHousekeepingSupervisorAccess = this.hasRoleCode('HOUSEKEEPING_SUPERVISOR') ||
      this.hasAnyPermission(['housekeeping.task.assign', 'housekeeping.task.inspect', 'housekeeping.task.fail-inspection']);
    const hasHousekeepingTaskAccess = this.hasRoleCode('HOUSEKEEPING_STAFF') ||
      this.hasAnyPermission(['housekeeping.task.view', 'housekeeping.task.update', 'housekeeping.task.start', 'housekeeping.task.complete']);
    const hasMaintenanceAccess = this.hasRoleCode('MAINTENANCE_STAFF') ||
      this.hasRoleCode('MAINTENANCE_SUPERVISOR') ||
      this.hasAnyPermission(['maintenance.request.view', 'maintenance.request.update', 'maintenance.request.start', 'maintenance.request.complete']);

    if (!isManagementUser) {
      if (hasHousekeepingSupervisorAccess) return '/admin/housekeeping-maintenance/dashboard';
      if (hasHousekeepingTaskAccess) return '/admin/housekeeping-maintenance/tasks';
      if (hasMaintenanceAccess) return '/admin/housekeeping-maintenance/maintenance-requests';
    }

    if (this.hasAnyPermission('booking.view') && !this.hasAnyPermission('report.view')) {
      return '/admin/front-office/bookings';
    }
    if (this.hasPortalRole('Admin')) return '/admin/dashboard';

    return '/';
  }

  hasPermission(permission: string) {
    const normalized = permission.trim().toLowerCase();
    if (!normalized) return true;

    return this.currentUser()?.permissions.some(item => item.toLowerCase() === normalized) ?? false;
  }

  hasAnyPermission(permissions: string | readonly string[]) {
    const values = Array.isArray(permissions) ? permissions : [permissions];
    if (values.length === 0) return true;
    return values.some(permission => this.hasPermission(permission));
  }

  hasRoleCode(roleCode: string) {
    const normalized = roleCode.trim().toUpperCase();
    return this.currentUser()?.roleCodes.some(item => item.toUpperCase() === normalized) ?? false;
  }

  hasAnyRoleCode(roleCodes: readonly string[]) {
    return roleCodes.some(roleCode => this.hasRoleCode(roleCode));
  }

  hasPortalRole(requiredRole: 'Owner' | 'Admin') {
    const user = this.currentUser();
    if (!user) return false;

    if (requiredRole === 'Owner') {
      return user.role === 'Owner' || this.hasRoleCode('OWNER') || user.userType === 'Owner';
    }

    const adminUserTypes = ['SuperAdmin', 'HotelAdmin', 'Manager', 'Staff', 'ApiClient'];
    const adminRoleCodes = [
      'SUPER_ADMIN',
      'HOTEL_ADMIN',
      'GENERAL_MANAGER',
      'FRONT_DESK',
      'RESERVATION_STAFF',
      'ACCOUNTANT',
      'HOUSEKEEPING_SUPERVISOR',
      'HOUSEKEEPING_STAFF',
      'MAINTENANCE_SUPERVISOR',
      'MAINTENANCE_STAFF',
      'STAFF',
    ];

    return user.role === 'Admin' ||
      this.hasRoleCode('OWNER') ||
      user.userType === 'Owner' ||
      user.roles.some(role => role === 'Admin' || role.endsWith('Manager') || role.includes('Staff')) ||
      adminUserTypes.includes(user.userType) ||
      user.roleCodes.some(code => adminRoleCodes.includes(code));
  }

  canAccessHotel(hotelId: string) {
    return this.currentUser()?.hotels.some(hotel => hotel.hotelId === hotelId && hotel.canAccessHotel) ?? false;
  }

  setSelectedHotelContext(hotelId: string, hotelName?: string) {
    const nextHotelId = hotelId.trim();
    if (!nextHotelId) return;

    this.currentUser.update(current => {
      if (!current) return current;

      const matchedHotel = current.hotels.find(hotel => hotel.hotelId === nextHotelId);
      const nextHotelName = matchedHotel?.hotelName?.trim() || hotelName?.trim() || current.selectedHotelName?.trim() || '';

      if (current.selectedHotelId === nextHotelId && current.selectedHotelName === nextHotelName) {
        return current;
      }

      return {
        ...current,
        selectedHotelId: nextHotelId,
        selectedHotelName: nextHotelName,
      };
    });
  }

  applyHotelScope(defaultHotelIds: readonly string[] | null | undefined, hotelOptions: readonly HotelScopeOption[] = []) {
    this.hotelScopeIds = normalizeHotelScopeIds(defaultHotelIds);
    this.hotelScopeOptions = normalizeHotelScopeOptions(hotelOptions);
    if (!this.hotelScopeIds.length && this.hotelScopeOptions.length === 0) {
      return;
    }

    this.currentUser.update(current => {
      if (!current) return current;
      return this.applyStoredHotelScope(current);
    });
  }

  private toAuthState(res: AuthResponse): AuthState {
    const user = res.user;
    const roles = user.roles ?? [];
    const roleCodes = user.roleCodes ?? [];
    const permissions = user.permissions ?? [];
    const hotels = user.hotels ?? [];
    const menus = user.menus ?? [];
    const role = this.pickPrimaryRole(user);
    const name = user.fullName || [user.firstName, user.lastName].filter(Boolean).join(' ') || user.email || user.mobileNumber || 'User';
    const primaryHotel = hotels.find(hotel => hotel.isPrimaryHotel && hotel.canAccessHotel) ?? hotels.find(hotel => hotel.canAccessHotel);

    return {
      userId: user.userId,
      firstName: user.firstName,
      lastName: user.lastName,
      fullName: user.fullName,
      email: user.email,
      name,
      role,
      roles,
      roleCodes,
      userType: user.userType ?? role,
      permissions,
      hotels,
      menus,
      selectedHotelId: primaryHotel?.hotelId,
      selectedHotelName: primaryHotel?.hotelName,
      accessToken: res.accessToken,
      accessTokenExpiresAt: this.readAccessTokenExpiresAt(res.accessToken),
    };
  }

  private mergeAuthState(current: AuthState | null, res: RefreshTokenResponse) {
    if (res.user) {
      return this.preserveSelectedHotelContext(current, this.toAuthState({ accessToken: res.accessToken, user: res.user }));
    }

    return current
      ? { ...current, accessToken: res.accessToken, accessTokenExpiresAt: this.readAccessTokenExpiresAt(res.accessToken) }
      : null;
  }

  private mergeMeUser(res: MeResponse): AuthUser {
    return {
      ...res.user,
      roles: res.user.roles ?? res.roles ?? [],
      permissions: res.user.permissions ?? res.permissions ?? [],
      hotels: res.user.hotels ?? res.hotels ?? [],
      menus: res.user.menus ?? res.menus ?? [],
    };
  }

  private pickPrimaryRole(user: AuthUser): string {
    const roles = user.roles ?? [];
    const roleCodes = user.roleCodes ?? [];
    if (roles.includes('Admin') || roleCodes.includes('SUPER_ADMIN')) return 'Admin';
    if (roles.includes('Owner') || roleCodes.includes('OWNER')) return 'Owner';
    if (user.userType === 'Customer' || roles.includes('Customer') || roleCodes.includes('CUSTOMER')) return 'Customer';
    if (['SuperAdmin', 'HotelAdmin', 'Manager', 'Staff', 'ApiClient'].includes(user.userType ?? '')) return 'Admin';
    if (roleCodes.some(code => code !== 'CUSTOMER')) return 'Admin';

    return roles[0] ?? 'Customer';
  }

  private preserveSelectedHotelContext(current: AuthState | null, next: AuthState): AuthState {
    const selectedHotelId = current?.selectedHotelId?.trim();
    if (!selectedHotelId) return next;

    const selectedHotel = next.hotels.find(hotel => hotel.hotelId === selectedHotelId);
    if (selectedHotel) {
      return {
        ...next,
        selectedHotelId: selectedHotel.hotelId,
        selectedHotelName: selectedHotel.hotelName,
      };
    }

    const selectedHotelName = current?.selectedHotelName?.trim();
    if (selectedHotelName) {
      return {
        ...next,
        selectedHotelId,
        selectedHotelName,
      };
    }

    return next;
  }

  private setAuthState(state: AuthState | null) {
    this.currentUser.set(state ? this.applyStoredHotelScope(state) : null);
    if (!state) {
      this.hotelScopeIds = [];
      this.hotelScopeOptions = [];
      this.hotelScopePreference.clearScope();
      this.clearRefreshTimer();
      return;
    }

    this.registerActivityListeners();
    this.scheduleActiveRefresh(state);
  }

  private applyStoredHotelScope(state: AuthState): AuthState {
    if (!this.hotelScopeIds.length && this.hotelScopeOptions.length === 0) {
      return state;
    }

    const selectedIds = new Set(this.hotelScopeIds);
    const fullHotelList = mergeHotelScopeOptions(state.hotels, this.hotelScopeOptions);
    const scopedHotels = selectedIds.size
      ? fullHotelList.filter(hotel => selectedIds.has(hotel.hotelId))
      : fullHotelList;

    if (!scopedHotels.length) {
      return state;
    }

    const selectedHotel = scopedHotels.find(hotel => hotel.hotelId === state.selectedHotelId) ?? scopedHotels[0];
    return {
      ...state,
      hotels: scopedHotels,
      selectedHotelId: selectedHotel.hotelId,
      selectedHotelName: selectedHotel.hotelName,
    };
  }

  private scheduleActiveRefresh(state: AuthState) {
    this.clearRefreshTimer();
    if (!this.isBrowser() || !state.accessTokenExpiresAt) return;

    const delayMs = state.accessTokenExpiresAt - Date.now() - this.proactiveRefreshSkewMs;
    this.refreshTimer = setTimeout(() => this.refreshIfRecentlyActive(), Math.max(delayMs, 0));
  }

  private refreshIfRecentlyActive() {
    const user = this.currentUser();
    if (!user?.accessTokenExpiresAt) return;

    if (Date.now() - this.lastActivityAt <= this.activeRefreshWindowMs) {
      this.startProactiveRefresh();
      return;
    }

    this.clearRefreshTimer();
  }

  private registerActivityListeners() {
    if (!this.isBrowser() || this.activityListenersRegistered) return;

    this.activityListenersRegistered = true;
    const options: AddEventListenerOptions = { passive: true, capture: true };
    ['click', 'keydown', 'mousemove', 'scroll', 'touchstart', 'focus'].forEach(eventName =>
      window.addEventListener(eventName, this.recordActivity, options)
    );
  }

  private readonly recordActivity = () => {
    this.lastActivityAt = Date.now();
    const user = this.currentUser();
    if (!user?.accessTokenExpiresAt) return;

    const remainingMs = user.accessTokenExpiresAt - Date.now();
    if (remainingMs > 0 && remainingMs <= this.proactiveRefreshSkewMs) {
      this.startProactiveRefresh();
    }
  };

  private startProactiveRefresh() {
    if (this.proactiveRefreshSubscription || !this.currentUser()) return;

    this.proactiveRefreshSubscription = this.refresh().subscribe({
      error: () => {
        this.proactiveRefreshSubscription = null;
        this.setAuthState(null);
        const loginRoute = this.router.url.startsWith('/admin') || this.router.url.startsWith('/owner')
          ? '/auth/admin-login'
          : '/auth/login';
        this.router.navigate([loginRoute], {
          queryParams: { returnUrl: this.router.url, sessionExpired: '1' },
        });
      },
      complete: () => this.proactiveRefreshSubscription = null,
    });
  }

  private clearRefreshTimer() {
    if (this.refreshTimer) {
      clearTimeout(this.refreshTimer);
      this.refreshTimer = null;
    }
  }

  private readAccessTokenExpiresAt(token: string) {
    if (!this.isBrowser()) return null;
    const payload = this.readJwtPayload(token);
    return typeof payload?.['exp'] === 'number' ? payload['exp'] * 1000 : null;
  }

  private savedDefaultLandingUrl(userId: string) {
    if (!this.isBrowser()) return null;
    const route = this.routeForLandingKey(localStorage.getItem(`atithi.defaultLandingPage.${userId}`));
    if (!route) return null;
    if (route.startsWith('/owner/')) {
      return this.hasPortalRole('Owner') ? route : null;
    }
    if (!route.startsWith('/admin/')) return null;
    if (!this.hasPortalRole('Admin')) return null;

    if (route.includes('/front-office/bookings')) {
      return this.hasAnyPermission('booking.view') ? route : null;
    }
    if (route.includes('/housekeeping-maintenance/dashboard')) {
      return this.hasAnyPermission(['housekeeping.task.assign', 'housekeeping.task.inspect', 'housekeeping.task.fail-inspection']) ? route : null;
    }
    if (route.includes('/housekeeping-maintenance/tasks')) {
      return this.hasAnyPermission(['housekeeping.task.view', 'housekeeping.task.update']) ? route : null;
    }
    if (route.includes('/dashboards/') || route.endsWith('/dashboard')) {
      return this.hasAnyPermission('report.view') || this.hasAnyRoleCode(['SUPER_ADMIN', 'HOTEL_ADMIN', 'GENERAL_MANAGER', 'OWNER']) ? route : null;
    }

    return route;
  }

  private routeForLandingKey(key: string | null) {
    switch (key) {
      case 'AdminDashboard':
        return '/admin/dashboard';
      case 'FrontOfficeBookings':
        return '/admin/front-office/bookings';
      case 'HousekeepingDashboard':
        return '/admin/housekeeping-maintenance/dashboard';
      case 'HousekeepingTasks':
        return '/admin/housekeeping-maintenance/tasks';
      case 'ReportsManagement':
        return '/admin/dashboards/management';
      case 'OwnerDashboard':
        return '/owner/dashboard';
      case 'OwnerHotelDashboard':
        return '/owner/hotel-dashboard';
      default:
        return null;
    }
  }

  private readJwtPayload(token: string): Record<string, unknown> | null {
    const parts = token.split('.');
    if (parts.length < 2) return null;

    try {
      const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
      const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, '=');
      return JSON.parse(atob(padded)) as Record<string, unknown>;
    } catch {
      return null;
    }
  }

  private isBrowser() {
    return typeof window !== 'undefined' && typeof atob !== 'undefined';
  }
}

function mergeHotelScopeOptions(currentHotels: readonly UserHotel[], hotelOptions: readonly HotelScopeOption[]) {
  if (!hotelOptions.length) {
    return [...currentHotels];
  }

  const currentById = new Map(currentHotels.map(hotel => [hotel.hotelId, hotel]));
  return hotelOptions.map(option => ({
    ...(currentById.get(option.hotelId) ?? {}),
    hotelId: option.hotelId,
    hotelName: option.hotelName,
    isPrimaryHotel: option.isPrimaryHotel,
    canAccessHotel: option.canAccessHotel,
  }) as UserHotel);
}

function normalizeHotelScopeIds(defaultHotelIds: readonly string[] | null | undefined) {
  return Array.from(new Set((defaultHotelIds ?? [])
    .map(hotelId => hotelId.trim())
    .filter((hotelId): hotelId is string => !!hotelId)));
}

function normalizeHotelScopeOptions(hotelOptions: readonly HotelScopeOption[]) {
  const seen = new Set<string>();
  const normalized: HotelScopeOption[] = [];

  for (const option of hotelOptions) {
    const hotelId = option.hotelId?.trim();
    if (!hotelId || seen.has(hotelId)) continue;
    seen.add(hotelId);
    normalized.push({
      hotelId,
      hotelName: option.hotelName?.trim() || hotelId,
      isPrimaryHotel: !!option.isPrimaryHotel,
      canAccessHotel: option.canAccessHotel !== false,
    });
  }

  return normalized;
}
