import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import type {
  AuditLog,
  CustomerAccount,
  HotelAccess,
  HotelAccessSaveRequest,
  LoginActivity,
  MenuPermission,
  PagedResponse,
  Permission,
  RoleMenuPermissionSaveRequest,
  RolePermissionSaveRequest,
  SecurityListQuery,
  SecurityRole,
  SecurityRoleSaveRequest,
  SecurityUser,
  SecurityUserListQuery,
  SecurityUserSaveRequest,
  UserSession,
} from '../models/identity-access.model';

@Injectable({ providedIn: 'root' })
export class IdentityAccessService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/security';

  listUsers(query: SecurityUserListQuery = {}) {
    return this.http.get<PagedResponse<SecurityUser>>(`${this.baseUrl}/users`, {
      params: this.params(query),
    });
  }

  createUser(request: SecurityUserSaveRequest) {
    return this.http.post<{ userId: string }>(`${this.baseUrl}/users`, request);
  }

  updateUser(userId: string, request: SecurityUserSaveRequest) {
    return this.http.put<void>(`${this.baseUrl}/users/${userId}`, request);
  }

  lockUser(userId: string, reason?: string) {
    return this.http.post<void>(`${this.baseUrl}/users/${userId}/lock`, { reason });
  }

  unlockUser(userId: string) {
    return this.http.post<void>(`${this.baseUrl}/users/${userId}/unlock`, {});
  }

  resetUserPassword(userId: string, temporaryPassword: string) {
    return this.http.post<void>(`${this.baseUrl}/users/${userId}/reset-password`, { temporaryPassword });
  }

  setUserRoles(userId: string, roleIds: number[]) {
    return this.http.put<void>(`${this.baseUrl}/users/${userId}/roles`, roleIds);
  }

  listRoles() {
    return this.http.get<SecurityRole[]>(`${this.baseUrl}/roles`);
  }

  createRole(request: SecurityRoleSaveRequest) {
    return this.http.post<{ roleId: number }>(`${this.baseUrl}/roles`, request);
  }

  updateRole(roleId: number, request: SecurityRoleSaveRequest) {
    return this.http.put<void>(`${this.baseUrl}/roles/${roleId}`, request);
  }

  listPermissions() {
    return this.http.get<Permission[]>(`${this.baseUrl}/permissions`);
  }

  getRolePermissions(roleId: number) {
    return this.http.get<Permission[]>(`${this.baseUrl}/roles/${roleId}/permissions`);
  }

  setRolePermissions(roleId: number, request: RolePermissionSaveRequest) {
    return this.http.put<void>(`${this.baseUrl}/roles/${roleId}/permissions`, request);
  }

  listMenus() {
    return this.http.get<MenuPermission[]>(`${this.baseUrl}/menus`);
  }

  getRoleMenus(roleId: number) {
    return this.http.get<MenuPermission[]>(`${this.baseUrl}/roles/${roleId}/menus`);
  }

  setRoleMenus(roleId: number, request: RoleMenuPermissionSaveRequest) {
    return this.http.put<void>(`${this.baseUrl}/roles/${roleId}/menus`, request);
  }

  getHotelAccess(userId: string) {
    return this.http.get<HotelAccess[]>(`${this.baseUrl}/users/${userId}/hotel-access`);
  }

  setHotelAccess(userId: string, request: HotelAccessSaveRequest) {
    return this.http.put<void>(`${this.baseUrl}/users/${userId}/hotel-access`, request);
  }

  listCustomerAccounts(query: SecurityListQuery = {}) {
    return this.http.get<PagedResponse<CustomerAccount>>(`${this.baseUrl}/customer-accounts`, {
      params: this.params(query),
    });
  }

  listLoginActivity(query: SecurityListQuery = {}) {
    return this.http.get<PagedResponse<LoginActivity>>(`${this.baseUrl}/login-activity`, {
      params: this.params(query),
    });
  }

  listActiveSessions(query: SecurityListQuery = {}) {
    return this.http.get<PagedResponse<UserSession>>(`${this.baseUrl}/active-sessions`, {
      params: this.params(query),
    });
  }

  revokeSession(sessionId: string, reason?: string) {
    return this.http.post<void>(`${this.baseUrl}/sessions/${sessionId}/revoke`, { reason });
  }

  listAuditLogs(query: SecurityListQuery = {}) {
    return this.http.get<PagedResponse<AuditLog>>(`${this.baseUrl}/audit-logs`, {
      params: this.params(query),
    });
  }

  listPermissionChangeLog(query: SecurityListQuery = {}) {
    return this.http.get<PagedResponse<AuditLog>>(`${this.baseUrl}/permission-change-log`, {
      params: this.params(query),
    });
  }

  private params(query: object) {
    let params = new HttpParams();

    for (const [key, value] of Object.entries(query as Record<string, unknown>)) {
      if (value === undefined || value === null || value === '') {
        continue;
      }

      params = params.set(key, String(value));
    }

    return params;
  }
}
