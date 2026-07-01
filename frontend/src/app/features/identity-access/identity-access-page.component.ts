import { CommonModule } from '@angular/common';
import { Component, DestroyRef, HostListener, OnInit, computed, effect, inject, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { AuthService } from '../../core/auth/auth.service';
import { HasPermissionDirective } from '../../core/directives/has-permission.directive';
import type {
  AuditLog,
  CustomerAccount,
  HotelAccess,
  LoginActivity,
  MenuPermission,
  MenuPermissionFlag,
  Permission,
  SecurityRole,
  SecurityRoleSaveRequest,
  SecurityUser,
  SecurityUserSaveRequest,
  UserSession,
} from '../../core/models/identity-access.model';
import { IdentityAccessService } from '../../core/services/identity-access.service';
import { ListPreferencesService, normalizeRowsPerPage } from '../../core/services/list-preferences.service';
import { TranslationService } from '../../core/services/translation.service';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { PmsScreenLoaderComponent } from '../../shared/pms-ui';

type IdentityTab =
  | 'users'
  | 'roles'
  | 'permissions'
  | 'role-permissions'
  | 'menu-permissions'
  | 'hotel-access'
  | 'staff-profiles'
  | 'customers'
  | 'login-activity'
  | 'sessions'
  | 'audit';

type UserSortColumn = 'fullName' | 'userType' | 'status' | 'lastLogin';
type RoleSortColumn = 'roleCode' | 'roleName' | 'status' | 'userCount' | 'permissionCount';
type PermissionSortColumn = 'moduleName' | 'permissionCode' | 'permissionName' | 'status' | 'canAccess';
type MenuSortColumn = 'menu' | 'route' | 'granted';
type HotelSortColumn = 'hotelName' | 'access' | 'primary' | 'status';
type StaffProfileSortColumn = 'hotelName' | 'employeeId' | 'department' | 'designation' | 'status';
type CustomerSortColumn = 'account' | 'username' | 'mobile' | 'emailVerified' | 'mobileVerified' | 'status' | 'lastLogin' | 'created';
type ActivitySortColumn = 'when' | 'user' | 'type' | 'identifier' | 'status' | 'ip' | 'device';
type SessionSortColumn = 'user' | 'type' | 'status' | 'started' | 'lastActivity' | 'expires' | 'ip';
type AuditSortColumn = 'when' | 'actor' | 'action' | 'entity' | 'hotel' | 'ip';
type SortDirection = 'asc' | 'desc';
type UserExportFormat = 'Excel' | 'Pdf' | 'Csv';
type ExportSection = 'roles' | 'permissions' | 'role-permissions' | 'menu-permissions' | 'hotel-access' | 'staff-profiles' | 'customers' | 'login-activity' | 'sessions' | 'audit';
type ExportCell = string | number | boolean | null | undefined;
type UserConfirmAction = 'lock' | 'reset-password';
type IdentityTabGroup = 'users' | 'roles-permissions' | 'hotel-access' | 'staff-profiles' | 'sessions' | 'audit';

interface TableSort<TColumn extends string> {
  column: TColumn;
  direction: SortDirection;
}

type UserSort = TableSort<UserSortColumn>;

interface ExportPayload {
  title: string;
  fileBaseName: string;
  headers: string[];
  rows: ExportCell[][];
}

interface PermissionGroup {
  moduleName: string;
  permissions: Permission[];
}

interface MenuRow {
  node: MenuPermission;
  depth: number;
}

interface UserConfirmDialog {
  action: UserConfirmAction;
  user: SecurityUser;
}

interface IdentityTabItem {
  id: IdentityTab;
  labelKey: string;
  label: string;
}

interface IdentityTabGroupItem {
  id: IdentityTabGroup;
  labelKey: string;
  label: string;
  defaultTab: IdentityTab;
}

@Component({
  selector: 'app-identity-access-page',
  standalone: true,
  imports: [CommonModule, FormsModule, HasPermissionDirective, PmsScreenLoaderComponent],
  template: `
    <section class="mainTable-right identity-surface">
      <section class="legacy-client-title-row identity-title-row">
        <h3>{{ pageTitle() }}</h3>
        <span>{{ t('identity.subtitle', 'Identity, roles, permissions, menus, hotel access, staff profiles, sessions, and audit controls.') }}</span>
      </section>

      <section class="identity-summary-grid">
        <article class="identity-metric">
          <span>{{ t('identity.metric.activeUsers', 'Active Users') }}</span>
          <strong>{{ activeUsersTotal() }}</strong>
        </article>
        <article class="identity-metric">
          <span>{{ t('identity.metric.lockedUsers', 'Locked Users') }}</span>
          <strong>{{ lockedUsersTotal() }}</strong>
        </article>
        <article class="identity-metric">
          <span>{{ t('identity.metric.failedLoginsToday', 'Failed Logins Today') }}</span>
          <strong>{{ failedLoginsTodayTotal() }}</strong>
        </article>
        <article class="identity-metric">
          <span>{{ t('identity.metric.activeSessions', 'Active Sessions') }}</span>
          <strong>{{ activeSessionsTotal() }}</strong>
        </article>
      </section>

      <section class="legacy-client-panel identity-panel">
        <section class="identity-body">
          @if (toast()) {
            <section class="identity-toast">{{ toast() }}</section>
          }
          @if (error()) {
            <section class="identity-error">{{ error() }}</section>
          }

          @if (activeTabGroup() === 'users') {
            <nav class="identity-subtabs" [attr.aria-label]="t('identity.tabs.usersAria', 'User sections')">
              @for (tab of userTabs; track tab.id) {
                <button type="button" [class.active]="activeTab() === tab.id" (click)="setActiveTab(tab.id)">
                  {{ tabLabel(tab) }}
                </button>
              }
            </nav>
          }

          @if (activeTabGroup() === 'roles-permissions') {
            <nav class="identity-subtabs" [attr.aria-label]="t('identity.tabs.rolesPermissionsAria', 'Roles and permissions sections')">
              @for (tab of rolePermissionTabs; track tab.id) {
                <button type="button" [class.active]="activeTab() === tab.id" (click)="setActiveTab(tab.id)">
                  {{ tabLabel(tab) }}
                </button>
              }
            </nav>
          }

          @if (activeTabGroup() === 'sessions') {
            <nav class="identity-subtabs" [attr.aria-label]="t('identity.tabs.sessionsAria', 'Session sections')">
              @for (tab of sessionTabs; track tab.id) {
                <button type="button" [class.active]="activeTab() === tab.id" (click)="setActiveTab(tab.id)">
                  {{ tabLabel(tab) }}
                </button>
              }
            </nav>
          }

          @if (userEditorOpen() && (activeTab() === 'users' || activeTab() === 'customers')) {
            <section class="identity-editor">
              <header>
                <h4>{{ editingCustomerUser() ? t('identity.customers.editUser', 'Edit Customer User') : (editingUserId() ? t('identity.users.editUser', 'Edit User') : t('identity.users.addUser', 'Add User')) }}</h4>
                <button type="button" class="amenity-row-action" (click)="closeUserEditor()">{{ t('common.close', 'Close') }}</button>
              </header>
              <section class="identity-form-grid">
                <label class="amenity-field">
                  <span>{{ t('identity.field.fullNameRequired', 'Full Name *') }}</span>
                  <input class="amenity-input" [(ngModel)]="userDraft.fullName" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('identity.field.userTypeRequired', 'User Type *') }}</span>
                  <select class="amenity-select" [(ngModel)]="userDraft.userType">
                    @for (type of userEditorTypeOptions(); track type) {
                      <option [value]="type">{{ userTypeLabel(type) }}</option>
                    }
                  </select>
                </label>
                <label class="amenity-field">
                  <span>{{ t('identity.field.usernameRequired', 'Username *') }}</span>
                  <input class="amenity-input" [(ngModel)]="userDraft.userName" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('identity.field.emailRequired', 'Email *') }}</span>
                  <input class="amenity-input" type="email" [(ngModel)]="userDraft.email" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('identity.field.mobileNumber', 'Mobile Number') }}</span>
                  <input class="amenity-input" type="tel" [(ngModel)]="userDraft.mobileNumber" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('identity.field.password', 'Password') }}</span>
                  <input class="amenity-input" type="password" [(ngModel)]="userDraft.password" />
                </label>
                <label class="amenity-field">
                  <span>{{ t('identity.field.statusRequired', 'Status *') }}</span>
                  <select class="amenity-select" [(ngModel)]="userDraft.status">
                    @for (status of userStatuses; track status) {
                      <option [value]="status">{{ statusLabel(status) }}</option>
                    }
                  </select>
                </label>
                <label class="identity-check">
                  <input type="checkbox" [(ngModel)]="userDraft.isMfaEnabled" />
                  <span>{{ t('identity.field.mfaRequired', 'MFA Required') }}</span>
                </label>
              </section>
              @if (!editingCustomerUser()) {
                <section class="identity-check-grid">
                  @for (role of roles(); track role.roleId) {
                    <label class="identity-check">
                      <input type="checkbox" [checked]="isUserRoleSelected(role.roleId)" (change)="toggleUserRole(role.roleId, $any($event.target).checked)" />
                      <span>{{ role.roleName }}</span>
                    </label>
                  }
                </section>
              }
              <section class="identity-editor-actions">
                <button type="button" class="amenity-cancel-button" (click)="closeUserEditor()">{{ t('common.cancel', 'Cancel') }}</button>
                <button type="button" class="amenity-primary-button" [disabled]="saving()" (click)="saveUser()">{{ t('identity.users.saveUser', 'Save User') }}</button>
              </section>
            </section>
          }

          @switch (activeTab()) {
            @case ('users') {
              <section class="identity-panel-stack">
                <header class="amenity-panel-toolbar identity-toolbar">
                  <label class="amenity-toolbar-field">
                    <span>{{ t('common.search', 'Search') }}</span>
                    <input class="amenity-input" type="search" [ngModel]="userSearch()" [placeholder]="t('identity.users.searchPlaceholder', 'Search name, email, mobile, username, or role')" (ngModelChange)="userSearch.set($event)" (keyup.enter)="applyUserFilters()" />
                  </label>
                  <label class="amenity-toolbar-field">
                    <span>{{ t('identity.field.userType', 'User Type') }}</span>
                    <select class="amenity-select" [ngModel]="userTypeFilter()" (ngModelChange)="setUserTypeFilter($event)">
                      <option value="">{{ t('identity.filter.allTypes', 'All Types') }}</option>
                      @for (type of availableUserTypes(); track type) {
                        <option [value]="type">{{ userTypeLabel(type) }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-toolbar-field">
                    <span>{{ t('common.status', 'Status') }}</span>
                    <select class="amenity-select" [ngModel]="userStatusFilter()" (ngModelChange)="setUserStatusFilter($event)">
                      <option value="">{{ t('identity.filter.allStatus', 'All Status') }}</option>
                      @for (status of userStatuses; track status) {
                        <option [value]="status">{{ statusLabel(status) }}</option>
                      }
                    </select>
                  </label>
                  <section class="toolbar-actions">
                    <button type="button" class="amenity-secondary-button" [disabled]="!hasUserFilters()" (click)="resetUserFilters()">{{ t('common.reset', 'Reset') }}</button>
                    <button type="button" class="amenity-primary-button" (click)="applyUserFilters()">{{ t('common.search', 'Search') }}</button>
                    <span class="identity-export-menu">
                      <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || userTotal() === 0" aria-haspopup="menu" [attr.aria-expanded]="userExportMenuOpen()" (click)="toggleUserExportMenu($event)">
                        <span class="identity-export-icon" aria-hidden="true"></span>
                        <span>{{ t('identity.users.export', 'Export') }}</span>
                        <span class="identity-export-arrow" aria-hidden="true"></span>
                      </button>
                      @if (userExportMenuOpen()) {
                        <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                          <button type="button" role="menuitem" (click)="exportUsers('Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                          <button type="button" role="menuitem" (click)="exportUsers('Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                          <button type="button" role="menuitem" (click)="exportUsers('Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                        </span>
                      }
                    </span>
                    <button *appHasPermission="'user.manage'" type="button" class="amenity-primary-button" (click)="openUserEditor()">{{ t('identity.users.addUser', 'Add User') }}</button>
                  </section>
                </header>

                @if (loading()) {
                  <app-pms-screen-loader mode="inline" [message]="t('identity.users.loadingUsers', 'Loading users')" [subtext]="''"></app-pms-screen-loader>
                } @else {
                  <section class="amenity-table-wrap">
                    <section class="amenity-table-scroll identity-table-scroll">
                      <table class="amenity-grid identity-user-grid">
                        <thead>
                          <tr>
                            <th scope="col" [attr.aria-sort]="userSortAria('fullName')">
                              <button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isUserSortedAsc('fullName')" [class.desc]="isUserSortedDesc('fullName')" (click)="setUserSort('fullName')">
                                {{ t('identity.column.fullName', 'Full Name') }}
                              </button>
                            </th>
                            <th scope="col">{{ t('identity.column.username', 'Username') }}</th>
                            <th scope="col">{{ t('identity.column.email', 'Email') }}</th>
                            <th scope="col">{{ t('identity.column.mobile', 'Mobile') }}</th>
                            <th scope="col" [attr.aria-sort]="userSortAria('userType')">
                              <button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isUserSortedAsc('userType')" [class.desc]="isUserSortedDesc('userType')" (click)="setUserSort('userType')">
                                {{ t('identity.column.userType', 'User Type') }}
                              </button>
                            </th>
                            <th scope="col">{{ t('identity.column.roles', 'Roles') }}</th>
                            <th scope="col">{{ t('identity.column.primaryHotel', 'Primary Hotel') }}</th>
                            <th scope="col">{{ t('identity.column.department', 'Department') }}</th>
                            <th scope="col" [attr.aria-sort]="userSortAria('status')">
                              <button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isUserSortedAsc('status')" [class.desc]="isUserSortedDesc('status')" (click)="setUserSort('status')">
                                {{ t('common.status', 'Status') }}
                              </button>
                            </th>
                            <th scope="col" [attr.aria-sort]="userSortAria('lastLogin')">
                              <button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isUserSortedAsc('lastLogin')" [class.desc]="isUserSortedDesc('lastLogin')" (click)="setUserSort('lastLogin')">
                                {{ t('identity.column.activity', 'Activity') }}
                              </button>
                            </th>
                            <th scope="col">{{ t('identity.column.security', 'Security') }}</th>
                            <th scope="col">{{ t('common.actions', 'Actions') }}</th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (user of sortedUsers(); track user.userId) {
                            <tr [class.identity-row-menu-open]="openUserActionMenuId() === user.userId">
                              <td><strong>{{ user.fullName }}</strong></td>
                              <td>{{ user.userName || '-' }}</td>
                              <td>{{ user.email || '-' }}</td>
                              <td>{{ user.mobileNumber || '-' }}</td>
                              <td><span class="identity-badge identity-user-type-badge">{{ userTypeLabel(user.userType) }}</span></td>
                              <td>
                                <span class="identity-badge-list" [attr.aria-label]="t('identity.column.roles', 'Roles')">
                                  @for (role of roleBadges(user.roles); track $index) {
                                    <span class="identity-badge identity-role-badge">{{ role }}</span>
                                  } @empty {
                                    <span class="identity-muted">-</span>
                                  }
                                </span>
                              </td>
                              <td>{{ user.primaryHotel || '-' }}</td>
                              <td>{{ user.department || '-' }}</td>
                              <td><span class="identity-badge identity-status" [class.attention]="user.status === 'Locked' || user.status === 'Blocked'">{{ statusLabel(user.status) }}</span></td>
                              <td>
                                <span class="identity-activity-stack">
                                  @if (user.lastLoginOnUtc) {
                                    <span><strong>{{ t('identity.activity.login', 'Login') }}</strong>{{ formatDate(user.lastLoginOnUtc) }}</span>
                                  } @else {
                                    <span class="identity-muted">{{ t('identity.activity.noLogin', 'No login') }}</span>
                                  }
                                  @if (user.lastActivityOnUtc) {
                                    <span><strong>{{ t('identity.activity.active', 'Active') }}</strong>{{ formatDate(user.lastActivityOnUtc) }}</span>
                                  }
                                  @if (user.passwordChangedOnUtc) {
                                    <span><strong>{{ t('identity.activity.password', 'Password') }}</strong>{{ formatDate(user.passwordChangedOnUtc) }}</span>
                                  }
                                  @if (user.createdOnUtc) {
                                    <span><strong>{{ t('identity.activity.created', 'Created') }}</strong>{{ formatDate(user.createdOnUtc) }}</span>
                                  }
                                </span>
                              </td>
                              <td>
                                <span class="identity-security-stack">
                                  <span class="identity-badge identity-security-badge" [class.enabled]="user.isMfaEnabled" [class.disabled]="!user.isMfaEnabled">
                                    {{ t('identity.column.mfa', 'MFA') }} {{ yesNo(!!user.isMfaEnabled) }}
                                  </span>
                                  <span class="identity-badge identity-count-badge" [class.attention]="(user.accessFailedCount ?? 0) > 0">
                                    {{ t('identity.column.failedAttempts', 'Failed') }} {{ user.accessFailedCount ?? 0 }}
                                  </span>
                                  @if (user.lockoutEndUtc) {
                                    <span class="identity-security-note">{{ t('identity.column.lockedUntil', 'Locked until') }} {{ formatDate(user.lockoutEndUtc) }}</span>
                                  }
                                </span>
                              </td>
                              <td class="identity-actions-cell">
                                <section class="identity-actions" [attr.aria-label]="t('identity.users.userActions', 'User actions')">
                                  <button type="button" class="amenity-row-action edit-icon-action" (click)="openUserEditor(user)">{{ t('common.edit', 'Edit') }}</button>
                                  <span class="identity-more-menu">
                                    <button type="button" class="amenity-row-action more-icon-action identity-more-trigger" aria-haspopup="menu" [attr.aria-expanded]="openUserActionMenuId() === user.userId" (click)="toggleUserActionMenu(user.userId, $event)">
                                      {{ t('common.more', 'More') }}
                                    </button>
                                    @if (openUserActionMenuId() === user.userId) {
                                      <span class="identity-more-popover" role="menu" (click)="$event.stopPropagation()">
                                        <button type="button" class="identity-more-close" [attr.aria-label]="t('common.close', 'Close')" (click)="closeUserActionMenu()">X</button>
                                        @if (canManageStaffHotelScope(user)) {
                                          <button type="button" role="menuitem" (click)="openHotelAccess(user)">{{ t('identity.action.hotels', 'Hotels') }}</button>
                                          <button type="button" role="menuitem" (click)="openStaffProfile(user)">{{ t('identity.action.staffProfile', 'Staff Profile') }}</button>
                                        }
                                        <button type="button" role="menuitem" (click)="resetPassword(user)">{{ t('identity.action.resetPassword', 'Reset Password') }}</button>
                                        @if (user.status === 'Locked') {
                                          <button type="button" role="menuitem" (click)="unlockUser(user)">{{ t('identity.action.unlock', 'Unlock') }}</button>
                                        } @else {
                                          <button type="button" role="menuitem" class="warn" (click)="lockUser(user)">{{ t('identity.action.lock', 'Lock') }}</button>
                                        }
                                      </span>
                                    }
                                  </span>
                                </section>
                              </td>
                            </tr>
                          } @empty {
                            <tr>
                              <td colspan="12">
                                <section class="identity-empty-state">{{ t('identity.users.empty', 'No users match the current filters.') }}</section>
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </section>
                    <footer class="identity-list-footer" [attr.aria-label]="t('identity.users.listSummaryAria', 'User list summary and paging')">
                      <span>{{ userListSummary() }}</span>
                      <section class="identity-list-pager">
                        <label>
                          <span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span>
                          <select class="amenity-select" [ngModel]="userPageSize()" (ngModelChange)="changeUserPageSize($event)">
                            @for (size of userPageSizeOptions(); track size) {
                              <option [ngValue]="size">{{ size }}</option>
                            }
                          </select>
                        </label>
                        <button type="button" class="amenity-secondary-button" [disabled]="isFirstUserPage()" (click)="goToUserPage(userPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                        <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: userPageNumber(), total: userTotalPages() }) }}</strong>
                        <button type="button" class="amenity-secondary-button" [disabled]="isLastUserPage()" (click)="goToUserPage(userPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                      </section>
                    </footer>
                  </section>
                }
              </section>
            }

            @case ('roles') {
              <section class="identity-split identity-role-layout">
                <section class="identity-editor identity-side-editor identity-role-editor">
                  <header>
                    <h4>{{ editingRoleId() ? t('identity.roles.editRole', 'Edit Role') : t('identity.roles.addRole', 'Add Role') }}</h4>
                    <button type="button" class="amenity-row-action" (click)="resetRoleDraft()">{{ t('identity.roles.newRole', 'New Role') }}</button>
                  </header>
                  <label class="amenity-field">
                    <span>{{ t('identity.field.roleCodeRequired', 'Role Code *') }}</span>
                    <input class="amenity-input" [(ngModel)]="roleDraft.roleCode" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ t('identity.field.roleNameRequired', 'Role Name *') }}</span>
                    <input class="amenity-input" [(ngModel)]="roleDraft.roleName" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ t('common.description', 'Description') }}</span>
                    <textarea class="amenity-input" [(ngModel)]="roleDraft.description"></textarea>
                  </label>
                  <label class="amenity-field">
                    <span>{{ t('identity.field.securityRank', 'Security Rank') }}</span>
                    <input class="amenity-input" type="number" min="0" [(ngModel)]="roleDraft.securityRank" />
                  </label>
                  <label class="amenity-field">
                    <span>{{ t('identity.field.statusRequired', 'Status *') }}</span>
                    <select class="amenity-select" [(ngModel)]="roleDraft.status">
                      <option value="Active">{{ statusLabel('Active') }}</option>
                      <option value="Inactive">{{ statusLabel('Inactive') }}</option>
                    </select>
                  </label>
                  <label class="identity-check">
                    <input type="checkbox" [(ngModel)]="roleDraft.isSystemRole" />
                    <span>{{ t('identity.field.systemRole', 'System Role') }}</span>
                  </label>
                  <section class="identity-editor-actions">
                    <button type="button" class="amenity-cancel-button" (click)="resetRoleDraft()">{{ t('identity.action.clear', 'Clear') }}</button>
                    <button type="button" class="amenity-primary-button" [disabled]="saving()" (click)="saveRole()">{{ t('identity.roles.saveRole', 'Save Role') }}</button>
                  </section>
                </section>

                <section class="amenity-table-wrap">
                  <section class="identity-table-utility-bar">
                    <span>{{ listSummary(roles().length, rolePageNumber(), rolePageSize(), t('identity.count.roles', 'roles')) }}</span>
                    <span class="identity-export-menu">
                      <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('roles')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('roles')" (click)="toggleExportMenu('roles', $event)">
                        <span class="identity-export-icon" aria-hidden="true"></span>
                        <span>{{ t('identity.users.export', 'Export') }}</span>
                        <span class="identity-export-arrow" aria-hidden="true"></span>
                      </button>
                      @if (isExportMenuOpen('roles')) {
                        <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                          <button type="button" role="menuitem" (click)="exportSection('roles', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('roles', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('roles', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                        </span>
                      }
                    </span>
                  </section>
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-role-grid">
                      <thead>
                        <tr>
                          <th [attr.aria-sort]="sortAria(roleSort(), 'roleCode')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(roleSort(), 'roleCode')" [class.desc]="isSortedDesc(roleSort(), 'roleCode')" (click)="setRoleSort('roleCode')">{{ t('identity.column.roleCode', 'Role Code') }}</button></th>
                          <th [attr.aria-sort]="sortAria(roleSort(), 'roleName')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(roleSort(), 'roleName')" [class.desc]="isSortedDesc(roleSort(), 'roleName')" (click)="setRoleSort('roleName')">{{ t('identity.column.roleName', 'Role Name') }}</button></th>
                          <th>{{ t('common.description', 'Description') }}</th>
                          <th>{{ t('identity.column.systemRole', 'System Role') }}</th>
                          <th>{{ t('identity.column.securityRank', 'Rank') }}</th>
                          <th [attr.aria-sort]="sortAria(roleSort(), 'status')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(roleSort(), 'status')" [class.desc]="isSortedDesc(roleSort(), 'status')" (click)="setRoleSort('status')">{{ t('common.status', 'Status') }}</button></th>
                          <th [attr.aria-sort]="sortAria(roleSort(), 'userCount')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(roleSort(), 'userCount')" [class.desc]="isSortedDesc(roleSort(), 'userCount')" (click)="setRoleSort('userCount')">{{ t('identity.metric.users', 'Users') }}</button></th>
                          <th [attr.aria-sort]="sortAria(roleSort(), 'permissionCount')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(roleSort(), 'permissionCount')" [class.desc]="isSortedDesc(roleSort(), 'permissionCount')" (click)="setRoleSort('permissionCount')">{{ t('identity.metric.permissions', 'Permissions') }}</button></th>
                          <th>{{ t('common.actions', 'Actions') }}</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (role of pagedRoles(); track role.roleId) {
                          <tr>
                            <td>{{ role.roleCode }}</td>
                            <td><strong>{{ role.roleName }}</strong></td>
                            <td>{{ role.description || '-' }}</td>
                            <td>{{ yesNo(role.isSystemRole) }}</td>
                            <td>{{ role.securityRank }}</td>
                            <td>{{ statusLabel(role.status) }}</td>
                            <td>{{ role.userCount }}</td>
                            <td>{{ role.permissionCount }}</td>
                            <td><button type="button" class="amenity-row-action edit-icon-action" (click)="editRole(role)">{{ t('common.edit', 'Edit') }}</button></td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                  <footer class="identity-list-footer">
                    <span>{{ listSummary(roles().length, rolePageNumber(), rolePageSize(), t('identity.count.roles', 'roles')) }}</span>
                    <section class="identity-list-pager">
                      <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="rolePageSize()" (ngModelChange)="changeRolePageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                      <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(rolePageNumber())" (click)="goToRolePage(rolePageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                      <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: rolePageNumber(), total: pageTotal(roles().length, rolePageSize()) }) }}</strong>
                      <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(roles().length, rolePageNumber(), rolePageSize())" (click)="goToRolePage(rolePageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                    </section>
                  </footer>
                </section>
              </section>
            }

            @case ('permissions') {
              <section class="identity-panel-stack">
                <header class="identity-catalog-toolbar">
                  <label class="amenity-toolbar-field">
                    <span>{{ t('identity.permissions.searchPermissions', 'Search Permissions') }}</span>
                    <input class="amenity-input" type="search" [ngModel]="permissionSearch()" [placeholder]="t('identity.permissions.searchPlaceholder', 'Search code, name, or module')" (ngModelChange)="permissionSearch.set($event); permissionPageNumber.set(1)" />
                  </label>
                  <label class="amenity-toolbar-field identity-sort-field">
                    <span>{{ t('identity.column.sortBy', 'Sort By') }}</span>
                    <select class="amenity-select" [ngModel]="permissionSort().column" (ngModelChange)="setPermissionSort($event)">
                      <option value="moduleName">{{ t('identity.column.module', 'Module') }}</option>
                      <option value="permissionCode">{{ t('identity.column.permissionCode', 'Permission Code') }}</option>
                      <option value="permissionName">{{ t('identity.column.permissionName', 'Permission Name') }}</option>
                      <option value="status">{{ t('common.status', 'Status') }}</option>
                    </select>
                  </label>
                  <section class="identity-catalog-totals" [attr.aria-label]="t('identity.permissions.catalogTotals', 'Permission catalog totals')">
                    <span><strong>{{ visiblePermissionGroups().length }}</strong> {{ t('identity.count.modules', 'modules') }}</span>
                    <span><strong>{{ visiblePermissionCount() }}</strong> {{ t('identity.count.permissions', 'permissions') }}</span>
                  </section>
                  <section class="identity-toolbar-actions">
                    <span class="identity-export-menu">
                      <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('permissions')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('permissions')" (click)="toggleExportMenu('permissions', $event)">
                        <span class="identity-export-icon" aria-hidden="true"></span>
                        <span>{{ t('identity.users.export', 'Export') }}</span>
                        <span class="identity-export-arrow" aria-hidden="true"></span>
                      </button>
                      @if (isExportMenuOpen('permissions')) {
                        <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                          <button type="button" role="menuitem" (click)="exportSection('permissions', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('permissions', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('permissions', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                        </span>
                      }
                    </span>
                  </section>
                </header>

                @if (visiblePermissionGroups().length > 0) {
                  <section class="identity-permission-groups identity-permission-catalog">
                    @for (group of visiblePermissionGroups(); track group.moduleName) {
                      <article class="identity-tree-section identity-permission-card">
                        <header class="identity-card-heading">
                          <h4>{{ group.moduleName }}</h4>
                          <span>{{ t('identity.permissions.permissionCount', '{count} permissions', { count: group.permissions.length }) }}</span>
                        </header>
                        <section class="identity-chip-grid">
                          @for (permission of group.permissions; track permission.permissionId) {
                            <span class="identity-permission-chip" [class.inactive]="permission.status !== 'Active'" [title]="permission.permissionName + ' - ' + (permission.description || permission.permissionCode)">
                              <strong>{{ permission.permissionCode }}</strong>
                              <small>{{ permission.permissionName }}</small>
                            </span>
                          }
                        </section>
                      </article>
                    }
                  </section>
                } @else {
                  <section class="identity-empty-state">{{ t('identity.permissions.empty', 'No permissions match the current search.') }}</section>
                }
                <footer class="identity-list-footer">
                  <span>{{ listSummary(visiblePermissionCount(), permissionPageNumber(), permissionPageSize(), t('identity.count.permissions', 'permissions')) }}</span>
                  <section class="identity-list-pager">
                    <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="permissionPageSize()" (ngModelChange)="changePermissionPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                    <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(permissionPageNumber())" (click)="goToPermissionPage(permissionPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                    <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: permissionPageNumber(), total: pageTotal(visiblePermissionCount(), permissionPageSize()) }) }}</strong>
                    <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(visiblePermissionCount(), permissionPageNumber(), permissionPageSize())" (click)="goToPermissionPage(permissionPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                  </section>
                </footer>
              </section>
            }

            @case ('role-permissions') {
              <section class="identity-panel-stack">
                <header class="identity-role-permission-toolbar">
                  <section class="identity-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.field.role', 'Role') }}</span>
                      <select class="amenity-select" [ngModel]="rolePermissionRoleId()" (ngModelChange)="changeRolePermissionRole($event)">
                        @for (role of roles(); track role.roleId) {
                          <option [ngValue]="role.roleId">{{ role.roleName }}</option>
                        }
                      </select>
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.rolePermissions.copyFromRole', 'Copy From Role') }}</span>
                      <select class="amenity-select" [ngModel]="copyPermissionRoleId()" (ngModelChange)="copyPermissionRoleId.set($event)">
                        <option [ngValue]="null">{{ t('identity.rolePermissions.selectRole', 'Select Role') }}</option>
                        @for (role of roles(); track role.roleId) {
                          <option [ngValue]="role.roleId">{{ role.roleName }}</option>
                        }
                      </select>
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.permissions.searchPermissions', 'Search Permissions') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="rolePermissionSearch()" [placeholder]="t('identity.rolePermissions.searchPlaceholder', 'Search role permissions')" (ngModelChange)="rolePermissionSearch.set($event); rolePermissionPageNumber.set(1)" />
                    </label>
                    <label class="amenity-toolbar-field identity-sort-field">
                      <span>{{ t('identity.column.sortBy', 'Sort By') }}</span>
                      <select class="amenity-select" [ngModel]="rolePermissionSort().column" (ngModelChange)="setRolePermissionSort($event)">
                        <option value="moduleName">{{ t('identity.column.module', 'Module') }}</option>
                        <option value="permissionCode">{{ t('identity.column.permissionCode', 'Permission Code') }}</option>
                        <option value="permissionName">{{ t('identity.column.permissionName', 'Permission Name') }}</option>
                        <option value="canAccess">{{ t('identity.column.access', 'Access') }}</option>
                        <option value="status">{{ t('common.status', 'Status') }}</option>
                      </select>
                    </label>
                    <section class="identity-catalog-totals" [attr.aria-label]="t('identity.rolePermissions.totals', 'Role permission totals')">
                      <span><strong>{{ selectedRolePermissionCount() }}</strong> {{ t('identity.count.selected', 'selected') }}</span>
                      <span><strong>{{ rolePermissionTotalCount() }}</strong> {{ t('identity.count.total', 'total') }}</span>
                    </section>
                  </section>
                  <section class="identity-toolbar-actions">
                    <span class="identity-export-menu">
                      <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('role-permissions')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('role-permissions')" (click)="toggleExportMenu('role-permissions', $event)">
                        <span class="identity-export-icon" aria-hidden="true"></span>
                        <span>{{ t('identity.users.export', 'Export') }}</span>
                        <span class="identity-export-arrow" aria-hidden="true"></span>
                      </button>
                      @if (isExportMenuOpen('role-permissions')) {
                        <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                          <button type="button" role="menuitem" (click)="exportSection('role-permissions', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('role-permissions', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('role-permissions', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                        </span>
                      }
                    </span>
                    <button type="button" class="amenity-secondary-button" (click)="copyRolePermissions()">{{ t('identity.rolePermissions.copyFromRole', 'Copy From Role') }}</button>
                    <button type="button" class="amenity-secondary-button" (click)="loadRolePermissions()">{{ t('common.reset', 'Reset') }}</button>
                    <button type="button" class="amenity-secondary-button" (click)="setAllRolePermissions(true)">{{ t('identity.action.selectAll', 'Select All') }}</button>
                    <button type="button" class="amenity-secondary-button" (click)="setAllRolePermissions(false)">{{ t('identity.action.clearAll', 'Clear All') }}</button>
                    <button type="button" class="amenity-primary-button" [disabled]="saving()" (click)="saveRolePermissions()">{{ t('identity.rolePermissions.savePermissions', 'Save Permissions') }}</button>
                  </section>
                </header>

                @if (visibleRolePermissionGroups().length > 0) {
                  <section class="identity-permission-groups identity-permission-matrix">
                    @for (group of visibleRolePermissionGroups(); track group.moduleName) {
                      <article class="identity-tree-section identity-role-permission-card">
                        <header class="identity-card-heading">
                          <section>
                            <h4>{{ group.moduleName }}</h4>
                            <span>{{ t('identity.count.selectedOfTotal', '{selected} of {total} selected', { selected: selectedInGroup(group), total: group.permissions.length }) }}</span>
                          </section>
                          <section class="identity-mini-actions">
                            <button type="button" class="amenity-row-action" (click)="toggleRolePermissionGroup(group, true)">{{ t('identity.action.select', 'Select') }}</button>
                            <button type="button" class="amenity-row-action warn" (click)="toggleRolePermissionGroup(group, false)">{{ t('identity.action.clear', 'Clear') }}</button>
                          </section>
                        </header>
                        <section class="identity-role-permission-list">
                          @for (permission of group.permissions; track permission.permissionId) {
                            <label class="identity-permission-toggle" [class.selected]="permission.canAccess">
                              <input type="checkbox" [checked]="permission.canAccess" (change)="toggleRolePermission(permission.permissionId, $any($event.target).checked)" />
                              <span>
                                <strong>{{ permission.permissionCode }}</strong>
                                <small>{{ permission.permissionName }}</small>
                              </span>
                            </label>
                          }
                        </section>
                      </article>
                    }
                  </section>
                } @else {
                  <section class="identity-empty-state">{{ t('identity.permissions.empty', 'No permissions match the current search.') }}</section>
                }
                <footer class="identity-list-footer">
                  <span>{{ listSummary(visibleRolePermissions().length, rolePermissionPageNumber(), rolePermissionPageSize(), t('identity.count.permissions', 'permissions')) }}</span>
                  <section class="identity-list-pager">
                    <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="rolePermissionPageSize()" (ngModelChange)="changeRolePermissionPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                    <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(rolePermissionPageNumber())" (click)="goToRolePermissionPage(rolePermissionPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                    <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: rolePermissionPageNumber(), total: pageTotal(visibleRolePermissions().length, rolePermissionPageSize()) }) }}</strong>
                    <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(visibleRolePermissions().length, rolePermissionPageNumber(), rolePermissionPageSize())" (click)="goToRolePermissionPage(rolePermissionPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                  </section>
                </footer>
              </section>
            }

            @case ('menu-permissions') {
              <section class="identity-panel-stack">
                <header class="identity-role-permission-toolbar">
                  <section class="identity-toolbar-row identity-menu-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.field.role', 'Role') }}</span>
                      <select class="amenity-select" [ngModel]="menuPermissionRoleId()" (ngModelChange)="changeMenuPermissionRole($event)">
                        @for (role of roles(); track role.roleId) {
                          <option [ngValue]="role.roleId">{{ role.roleName }}</option>
                        }
                      </select>
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.menuPermissions.searchMenus', 'Search Menus') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="menuPermissionSearch()" [placeholder]="t('identity.menuPermissions.searchPlaceholder', 'Search menu, code, or route')" (ngModelChange)="menuPermissionSearch.set($event); menuPageNumber.set(1)" />
                    </label>
                    <section class="identity-catalog-totals" [attr.aria-label]="t('identity.menuPermissions.totals', 'Menu permission totals')">
                      <span><strong>{{ grantedMenuActionCount() }}</strong> {{ t('identity.count.granted', 'granted') }}</span>
                      <span><strong>{{ menuActionTotalCount() }}</strong> {{ t('identity.count.actions', 'actions') }}</span>
                    </section>
                  </section>
                  <section class="identity-toolbar-actions">
                    <span class="identity-export-menu">
                      <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('menu-permissions')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('menu-permissions')" (click)="toggleExportMenu('menu-permissions', $event)">
                        <span class="identity-export-icon" aria-hidden="true"></span>
                        <span>{{ t('identity.users.export', 'Export') }}</span>
                        <span class="identity-export-arrow" aria-hidden="true"></span>
                      </button>
                      @if (isExportMenuOpen('menu-permissions')) {
                        <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                          <button type="button" role="menuitem" (click)="exportSection('menu-permissions', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('menu-permissions', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                          <button type="button" role="menuitem" (click)="exportSection('menu-permissions', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                        </span>
                      }
                    </span>
                    <button type="button" class="amenity-secondary-button" (click)="loadRoleMenus()">{{ t('common.reset', 'Reset') }}</button>
                    <button type="button" class="amenity-secondary-button" (click)="setAllMenuFlags(true)">{{ t('identity.action.grantAll', 'Grant All') }}</button>
                    <button type="button" class="amenity-secondary-button" (click)="setAllMenuFlags(false)">{{ t('identity.action.clearAll', 'Clear All') }}</button>
                    <button type="button" class="amenity-primary-button" [disabled]="saving()" (click)="saveRoleMenus()">{{ t('identity.menuPermissions.saveMenus', 'Save Menus') }}</button>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-menu-permission-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-menu-grid">
                      <thead>
                        <tr>
                          <th [attr.aria-sort]="sortAria(menuSort(), 'menu')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(menuSort(), 'menu')" [class.desc]="isSortedDesc(menuSort(), 'menu')" (click)="setMenuSort('menu')">{{ t('identity.column.menu', 'Menu') }}</button></th>
                          <th [attr.aria-sort]="sortAria(menuSort(), 'route')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(menuSort(), 'route')" [class.desc]="isSortedDesc(menuSort(), 'route')" (click)="setMenuSort('route')">{{ t('identity.column.route', 'Route') }}</button></th>
                          <th [attr.aria-sort]="sortAria(menuSort(), 'granted')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(menuSort(), 'granted')" [class.desc]="isSortedDesc(menuSort(), 'granted')" (click)="setMenuSort('granted')">{{ t('identity.column.granted', 'Granted') }}</button></th>
                          <th>{{ menuFlagLabel('canView') }}</th><th>{{ menuFlagLabel('canAdd') }}</th><th>{{ menuFlagLabel('canEdit') }}</th><th>{{ menuFlagLabel('canDelete') }}</th><th>{{ menuFlagLabel('canApprove') }}</th><th>{{ menuFlagLabel('canExport') }}</th><th>{{ t('common.actions', 'Actions') }}</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (row of visibleMenuRows(); track row.node.menuId) {
                          <tr [class.identity-child-menu]="row.depth > 0">
                            <td [style.padding-left.px]="13 + row.depth * 22"><strong>{{ menuName(row.node) }}</strong><span>{{ row.node.menuCode }}</span></td>
                            <td>{{ row.node.routePath || '-' }}</td>
                            <td>
                              <span class="identity-action-count" [class.has-access]="selectedMenuFlagCount(row.node) > 0">
                                {{ t('identity.count.ofTotal', '{count} of {total}', { count: selectedMenuFlagCount(row.node), total: menuFlags.length }) }}
                              </span>
                            </td>
                            @for (flag of menuFlags; track flag) {
                              <td class="amenity-check-cell identity-menu-check-cell">
                                <label class="identity-menu-check" [class.selected]="menuFlagValue(row.node, flag)" [attr.aria-label]="menuName(row.node) + ' ' + menuFlagLabel(flag)">
                                  <input type="checkbox" [checked]="menuFlagValue(row.node, flag)" (change)="toggleMenuFlag(row.node.menuId, flag, $any($event.target).checked)" />
                                  <span>{{ menuFlagValue(row.node, flag) ? t('identity.value.on', 'On') : t('identity.value.off', 'Off') }}</span>
                                </label>
                              </td>
                            }
                            <td class="identity-row-actions">
                              <button type="button" class="amenity-row-action" (click)="toggleMenuRow(row.node.menuId, true)">{{ t('identity.action.grant', 'Grant') }}</button>
                              <button type="button" class="amenity-row-action warn" (click)="toggleMenuRow(row.node.menuId, false)">{{ t('identity.action.clear', 'Clear') }}</button>
                            </td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="10">
                              <section class="identity-empty-state">{{ menuRows().length ? t('identity.menuPermissions.emptyFiltered', 'No menus match the current search.') : t('identity.menuPermissions.empty', 'No menu permissions are available for this role.') }}</section>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                  <footer class="identity-list-footer">
                    <span>{{ listSummary(filteredMenuRows().length, effectiveMenuPageNumber(), menuPageSize(), t('identity.count.menus', 'menus')) }}</span>
                    <section class="identity-list-pager">
                      <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="menuPageSize()" (ngModelChange)="changeMenuPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                      <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(effectiveMenuPageNumber())" (click)="goToMenuPage(effectiveMenuPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                      <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: effectiveMenuPageNumber(), total: pageTotal(filteredMenuRows().length, menuPageSize()) }) }}</strong>
                      <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(filteredMenuRows().length, effectiveMenuPageNumber(), menuPageSize())" (click)="goToMenuPage(effectiveMenuPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                    </section>
                  </footer>
                </section>
              </section>
            }

            @case ('hotel-access') {
              <section class="identity-panel-stack identity-hotel-access">
                <header class="identity-role-permission-toolbar identity-hotel-toolbar">
                  <section class="identity-toolbar-row identity-hotel-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.field.user', 'User') }}</span>
                      <select class="amenity-select" [ngModel]="hotelAccessUserId()" (ngModelChange)="selectHotelUser($event, false)">
                        <option value="">{{ t('identity.hotelAccess.selectUser', 'Select User') }}</option>
                        @for (user of hotelAccessUsers(); track user.userId) {
                          <option [value]="user.userId">{{ user.fullName }} - {{ userTypeLabel(user.userType) }}</option>
                        }
                      </select>
                    </label>

                    <section class="identity-user-context" [attr.aria-label]="t('identity.hotelAccess.selectedUserAria', 'Selected hotel access user')">
                      @if (selectedHotelAccessUser(); as selectedUser) {
                        <span>{{ t('identity.hotelAccess.selectedUser', 'Selected User') }}</span>
                        <strong>{{ selectedUser.fullName }}</strong>
                        <small>{{ userTypeLabel(selectedUser.userType) }} | {{ selectedUser.email || selectedUser.userName || '-' }}</small>
                      } @else {
                        <span>{{ t('identity.hotelAccess.selectedUser', 'Selected User') }}</span>
                        <strong>{{ t('identity.hotelAccess.noUserSelected', 'No user selected') }}</strong>
                        <small>{{ t('identity.hotelAccess.chooseUserHelp', 'Choose a staff/admin user to manage hotel access.') }}</small>
                      }
                    </section>

                    <section class="identity-catalog-totals identity-hotel-totals" [attr.aria-label]="t('identity.hotelAccess.totals', 'Hotel access totals')">
                      <span><strong>{{ accessibleHotelCount() }}</strong> {{ t('identity.count.granted', 'granted') }}</span>
                      <span><strong>{{ hotelAccess().length }}</strong> {{ t('identity.count.hotels', 'hotels') }}</span>
                      <span class="identity-primary-total"><strong>{{ primaryHotelName() || '-' }}</strong> {{ t('identity.count.primary', 'primary') }}</span>
                    </section>

                    <section class="identity-toolbar-actions identity-hotel-actions">
                      <span class="identity-export-menu">
                        <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('hotel-access')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('hotel-access')" (click)="toggleExportMenu('hotel-access', $event)">
                          <span class="identity-export-icon" aria-hidden="true"></span>
                          <span>{{ t('identity.users.export', 'Export') }}</span>
                          <span class="identity-export-arrow" aria-hidden="true"></span>
                        </button>
                        @if (isExportMenuOpen('hotel-access')) {
                          <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                            <button type="button" role="menuitem" (click)="exportSection('hotel-access', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('hotel-access', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('hotel-access', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                          </span>
                        }
                      </span>
                      <button type="button" class="amenity-secondary-button" [disabled]="!hotelAccessUserId() || loading()" (click)="loadHotelAccess()">{{ t('common.reset', 'Reset') }}</button>
                      <button type="button" class="amenity-primary-button" [disabled]="!hotelAccessUserId() || saving()" (click)="saveHotelAccess()">{{ t('identity.hotelAccess.saveAccess', 'Save Access') }}</button>
                    </section>
                  </section>
                </header>

                @if (hotelAccessUserId()) {
                  <section class="amenity-table-wrap identity-hotel-access-wrap">
                    <section class="amenity-table-scroll identity-table-scroll">
                      <table class="amenity-grid identity-hotel-grid">
                        <thead>
                          <tr>
                            <th [attr.aria-sort]="sortAria(hotelAccessSort(), 'hotelName')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(hotelAccessSort(), 'hotelName')" [class.desc]="isSortedDesc(hotelAccessSort(), 'hotelName')" (click)="setHotelAccessSort('hotelName')">{{ t('identity.column.hotel', 'Hotel') }}</button></th>
                            <th [attr.aria-sort]="sortAria(hotelAccessSort(), 'access')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(hotelAccessSort(), 'access')" [class.desc]="isSortedDesc(hotelAccessSort(), 'access')" (click)="setHotelAccessSort('access')">{{ t('identity.column.access', 'Access') }}</button></th>
                            <th [attr.aria-sort]="sortAria(hotelAccessSort(), 'primary')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(hotelAccessSort(), 'primary')" [class.desc]="isSortedDesc(hotelAccessSort(), 'primary')" (click)="setHotelAccessSort('primary')">{{ t('identity.column.primary', 'Primary') }}</button></th>
                            <th [attr.aria-sort]="sortAria(hotelAccessSort(), 'status')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(hotelAccessSort(), 'status')" [class.desc]="isSortedDesc(hotelAccessSort(), 'status')" (click)="setHotelAccessSort('status')">{{ t('common.status', 'Status') }}</button></th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (hotel of visibleHotelAccess(); track hotel.hotelId) {
                            <tr [class.identity-row-muted]="!hotel.canAccessHotel">
                              <td>
                                <strong>{{ hotel.hotelName }}</strong>
                                <span>{{ hotel.canAccessHotel ? t('identity.hotelAccess.accessGranted', 'Access granted') : t('identity.hotelAccess.noHotelAccess', 'No hotel access') }}</span>
                              </td>
                              <td class="amenity-check-cell">
                                <label class="identity-access-toggle" [class.selected]="hotel.canAccessHotel">
                                  <input class="amenity-checkbox" type="checkbox" [checked]="hotel.canAccessHotel" (change)="toggleHotelAccess(hotel.hotelId, $any($event.target).checked)" />
                                  <span>{{ hotel.canAccessHotel ? t('identity.value.granted', 'Granted') : t('identity.value.blocked', 'Blocked') }}</span>
                                </label>
                              </td>
                              <td class="amenity-check-cell">
                                <label class="identity-primary-toggle" [class.selected]="hotel.isPrimaryHotel" [class.disabled]="!hotel.canAccessHotel">
                                  <input class="amenity-checkbox" type="radio" name="primaryHotel" [checked]="hotel.isPrimaryHotel" [disabled]="!hotel.canAccessHotel" (change)="setPrimaryHotel(hotel.hotelId)" />
                                  <span>{{ hotel.canAccessHotel ? (hotel.isPrimaryHotel ? t('identity.value.primary', 'Primary') : t('identity.action.set', 'Set')) : t('identity.value.notApplicable', 'N/A') }}</span>
                                </label>
                              </td>
                              <td><span class="identity-status" [class.attention]="hotel.status !== 'Active'">{{ statusLabel(hotel.status) }}</span></td>
                            </tr>
                          } @empty {
                            <tr>
                              <td colspan="4">
                                <section class="identity-empty-state">{{ t('identity.hotelAccess.noHotels', 'No hotels are available for access mapping.') }}</section>
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </section>
                    <footer class="identity-list-footer">
                      <span>{{ listSummary(hotelAccess().length, hotelAccessPageNumber(), hotelAccessPageSize(), t('identity.count.hotels', 'hotels')) }}</span>
                      <section class="identity-list-pager">
                        <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="hotelAccessPageSize()" (ngModelChange)="changeHotelAccessPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                        <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(hotelAccessPageNumber())" (click)="goToHotelAccessPage(hotelAccessPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                        <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: hotelAccessPageNumber(), total: pageTotal(hotelAccess().length, hotelAccessPageSize()) }) }}</strong>
                        <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(hotelAccess().length, hotelAccessPageNumber(), hotelAccessPageSize())" (click)="goToHotelAccessPage(hotelAccessPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                      </section>
                    </footer>
                  </section>
                } @else {
                  <section class="identity-empty-state">{{ t('identity.hotelAccess.selectUserEmpty', 'Select a user to manage hotel access.') }}</section>
                }
              </section>
            }

            @case ('staff-profiles') {
              <section class="identity-panel-stack identity-staff-profiles">
                <header class="identity-role-permission-toolbar identity-hotel-toolbar">
                  <section class="identity-toolbar-row identity-hotel-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.field.user', 'User') }}</span>
                      <select class="amenity-select" [ngModel]="hotelAccessUserId()" (ngModelChange)="selectStaffProfileUser($event, false)">
                        <option value="">{{ t('identity.hotelAccess.selectUser', 'Select User') }}</option>
                        @for (user of hotelAccessUsers(); track user.userId) {
                          <option [value]="user.userId">{{ user.fullName }} - {{ userTypeLabel(user.userType) }}</option>
                        }
                      </select>
                    </label>

                    <section class="identity-user-context" [attr.aria-label]="t('identity.staffProfiles.selectedUserAria', 'Selected staff profile user')">
                      @if (selectedHotelAccessUser(); as selectedUser) {
                        <span>{{ t('identity.hotelAccess.selectedUser', 'Selected User') }}</span>
                        <strong>{{ selectedUser.fullName }}</strong>
                        <small>{{ userTypeLabel(selectedUser.userType) }} | {{ selectedUser.email || selectedUser.userName || '-' }}</small>
                      } @else {
                        <span>{{ t('identity.hotelAccess.selectedUser', 'Selected User') }}</span>
                        <strong>{{ t('identity.hotelAccess.noUserSelected', 'No user selected') }}</strong>
                        <small>{{ t('identity.staffProfiles.chooseUserHelp', 'Choose a staff/admin user to manage hotel-specific profile details.') }}</small>
                      }
                    </section>

                    <section class="identity-catalog-totals identity-hotel-totals" [attr.aria-label]="t('identity.staffProfiles.totals', 'Staff profile totals')">
                      <span><strong>{{ staffProfiles().length }}</strong> {{ t('identity.count.hotels', 'hotels') }}</span>
                      <span><strong>{{ completedStaffProfileCount() }}</strong> {{ t('identity.count.profiles', 'profiles') }}</span>
                      <span class="identity-primary-total"><strong>{{ primaryHotelName() || '-' }}</strong> {{ t('identity.count.primary', 'primary') }}</span>
                    </section>

                    <section class="identity-toolbar-actions identity-hotel-actions">
                      <span class="identity-export-menu">
                        <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('staff-profiles')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('staff-profiles')" (click)="toggleExportMenu('staff-profiles', $event)">
                          <span class="identity-export-icon" aria-hidden="true"></span>
                          <span>{{ t('identity.users.export', 'Export') }}</span>
                          <span class="identity-export-arrow" aria-hidden="true"></span>
                        </button>
                        @if (isExportMenuOpen('staff-profiles')) {
                          <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                            <button type="button" role="menuitem" (click)="exportSection('staff-profiles', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('staff-profiles', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('staff-profiles', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                          </span>
                        }
                      </span>
                      <button type="button" class="amenity-secondary-button" [disabled]="!hotelAccessUserId() || loading()" (click)="loadHotelAccess()">{{ t('common.reset', 'Reset') }}</button>
                      <button type="button" class="amenity-primary-button" [disabled]="!hotelAccessUserId() || saving()" (click)="saveStaffProfiles()">{{ t('identity.staffProfiles.saveProfiles', 'Save Profiles') }}</button>
                    </section>
                  </section>
                </header>

                @if (hotelAccessUserId()) {
                  <section class="amenity-table-wrap identity-staff-profile-wrap">
                    <section class="amenity-table-scroll identity-table-scroll">
                      <table class="amenity-grid identity-staff-profile-grid">
                        <thead>
                          <tr>
                            <th [attr.aria-sort]="sortAria(staffProfileSort(), 'hotelName')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(staffProfileSort(), 'hotelName')" [class.desc]="isSortedDesc(staffProfileSort(), 'hotelName')" (click)="setStaffProfileSort('hotelName')">{{ t('identity.column.hotel', 'Hotel') }}</button></th>
                            <th [attr.aria-sort]="sortAria(staffProfileSort(), 'employeeId')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(staffProfileSort(), 'employeeId')" [class.desc]="isSortedDesc(staffProfileSort(), 'employeeId')" (click)="setStaffProfileSort('employeeId')">{{ t('identity.column.employeeId', 'Employee Id') }}</button></th>
                            <th [attr.aria-sort]="sortAria(staffProfileSort(), 'department')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(staffProfileSort(), 'department')" [class.desc]="isSortedDesc(staffProfileSort(), 'department')" (click)="setStaffProfileSort('department')">{{ t('identity.column.department', 'Department') }}</button></th>
                            <th [attr.aria-sort]="sortAria(staffProfileSort(), 'designation')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(staffProfileSort(), 'designation')" [class.desc]="isSortedDesc(staffProfileSort(), 'designation')" (click)="setStaffProfileSort('designation')">{{ t('identity.column.designation', 'Designation') }}</button></th>
                            <th [attr.aria-sort]="sortAria(staffProfileSort(), 'status')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(staffProfileSort(), 'status')" [class.desc]="isSortedDesc(staffProfileSort(), 'status')" (click)="setStaffProfileSort('status')">{{ t('common.status', 'Status') }}</button></th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (hotel of visibleStaffProfiles(); track hotel.hotelId) {
                            <tr>
                              <td>
                                <strong>{{ hotel.hotelName }}</strong>
                                <span>{{ hotel.isPrimaryHotel ? t('identity.value.primary', 'Primary') : t('identity.hotelAccess.accessGranted', 'Access granted') }}</span>
                              </td>
                              <td><input class="identity-cell-input" [ngModel]="hotel.employeeId" [placeholder]="t('identity.placeholder.employeeId', 'Employee ID')" (ngModelChange)="updateStaffProfileField(hotel.hotelId, 'employeeId', $event)" /></td>
                              <td>{{ hotel.departmentName || t('identity.staffProfiles.departmentNotAssigned', 'Not assigned') }}</td>
                              <td><input class="identity-cell-input" [ngModel]="hotel.designation" [placeholder]="t('identity.placeholder.designation', 'Designation')" (ngModelChange)="updateStaffProfileField(hotel.hotelId, 'designation', $event)" /></td>
                              <td><span class="identity-status" [class.attention]="hotel.status !== 'Active'">{{ statusLabel(hotel.status) }}</span></td>
                            </tr>
                          } @empty {
                            <tr>
                              <td colspan="5">
                                <section class="identity-empty-state">{{ t('identity.staffProfiles.noHotels', 'Grant hotel access before adding staff profile details.') }}</section>
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </section>
                    <footer class="identity-list-footer">
                      <span>{{ listSummary(staffProfiles().length, staffProfilePageNumber(), staffProfilePageSize(), t('identity.count.profiles', 'profiles')) }}</span>
                      <section class="identity-list-pager">
                        <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="staffProfilePageSize()" (ngModelChange)="changeStaffProfilePageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                        <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(staffProfilePageNumber())" (click)="goToStaffProfilePage(staffProfilePageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                        <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: staffProfilePageNumber(), total: pageTotal(staffProfiles().length, staffProfilePageSize()) }) }}</strong>
                        <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(staffProfiles().length, staffProfilePageNumber(), staffProfilePageSize())" (click)="goToStaffProfilePage(staffProfilePageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                      </section>
                    </footer>
                  </section>
                } @else {
                  <section class="identity-empty-state">{{ t('identity.staffProfiles.selectUserEmpty', 'Select a user to manage staff profile details.') }}</section>
                }
              </section>
            }

            @case ('customers') {
              <section class="identity-panel-stack identity-customer-accounts">
                <header class="identity-role-permission-toolbar identity-customer-toolbar">
                  <section class="identity-toolbar-row identity-customer-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.customers.searchAccounts', 'Search Accounts') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="customerSearch()" [placeholder]="t('identity.customers.searchPlaceholder', 'Search email or mobile')" (ngModelChange)="customerSearch.set($event)" (keyup.enter)="loadCustomers(1)" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('common.status', 'Status') }}</span>
                      <select class="amenity-select" [ngModel]="customerStatus()" (ngModelChange)="customerStatus.set($event); loadCustomers(1)">
                        <option value="">{{ t('identity.filter.allStatus', 'All Status') }}</option>
                        @for (status of customerStatuses; track status) {
                          <option [value]="status">{{ statusLabel(status) }}</option>
                        }
                      </select>
                    </label>
                    <section class="identity-catalog-totals identity-customer-totals" [attr.aria-label]="t('identity.customers.totals', 'Customer account totals')">
                      <span><strong>{{ customerTotal() }}</strong> {{ t('identity.count.accounts', 'accounts') }}</span>
                      <span><strong>{{ emailVerifiedCustomerCount() }}</strong> {{ t('identity.count.emailVerified', 'email verified') }}</span>
                      <span><strong>{{ mobileVerifiedCustomerCount() }}</strong> {{ t('identity.count.mobileVerified', 'mobile verified') }}</span>
                    </section>
                    <section class="identity-toolbar-actions identity-customer-actions">
                      <button type="button" class="amenity-secondary-button" (click)="resetCustomerFilters()">{{ t('common.reset', 'Reset') }}</button>
                      <button type="button" class="amenity-primary-button" (click)="loadCustomers(1)">{{ t('common.search', 'Search') }}</button>
                      <span class="identity-export-menu">
                        <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('customers')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('customers')" (click)="toggleExportMenu('customers', $event)">
                          <span class="identity-export-icon" aria-hidden="true"></span>
                          <span>{{ t('identity.users.export', 'Export') }}</span>
                          <span class="identity-export-arrow" aria-hidden="true"></span>
                        </button>
                        @if (isExportMenuOpen('customers')) {
                          <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                            <button type="button" role="menuitem" (click)="exportSection('customers', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('customers', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('customers', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                          </span>
                        }
                      </span>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-customer-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-customer-grid">
                      <thead><tr>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'account')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'account')" [class.desc]="isSortedDesc(customerSort(), 'account')" (click)="setCustomerSort('account')">{{ t('identity.column.account', 'Account') }}</button></th>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'username')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'username')" [class.desc]="isSortedDesc(customerSort(), 'username')" (click)="setCustomerSort('username')">{{ t('identity.column.username', 'Username') }}</button></th>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'mobile')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'mobile')" [class.desc]="isSortedDesc(customerSort(), 'mobile')" (click)="setCustomerSort('mobile')">{{ t('identity.column.mobile', 'Mobile') }}</button></th>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'emailVerified')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'emailVerified')" [class.desc]="isSortedDesc(customerSort(), 'emailVerified')" (click)="setCustomerSort('emailVerified')">{{ t('identity.column.emailVerified', 'Email Verified') }}</button></th>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'mobileVerified')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'mobileVerified')" [class.desc]="isSortedDesc(customerSort(), 'mobileVerified')" (click)="setCustomerSort('mobileVerified')">{{ t('identity.column.mobileVerified', 'Mobile Verified') }}</button></th>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'status')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'status')" [class.desc]="isSortedDesc(customerSort(), 'status')" (click)="setCustomerSort('status')">{{ t('common.status', 'Status') }}</button></th>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'lastLogin')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'lastLogin')" [class.desc]="isSortedDesc(customerSort(), 'lastLogin')" (click)="setCustomerSort('lastLogin')">{{ t('identity.column.lastLogin', 'Last Login') }}</button></th>
                        <th [attr.aria-sort]="sortAria(customerSort(), 'created')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(customerSort(), 'created')" [class.desc]="isSortedDesc(customerSort(), 'created')" (click)="setCustomerSort('created')">{{ t('identity.column.created', 'Created') }}</button></th>
                        <th>{{ t('common.actions', 'Actions') }}</th>
                      </tr></thead>
                      <tbody>
                        @for (customer of sortedCustomerAccounts(); track customer.customerAccountId) {
                          <tr [class.identity-row-menu-open]="openUserActionMenuId() === customer.userId">
                            <td>
                              <strong>{{ customerDisplayName(customer) }}</strong>
                              <span>{{ customer.email || t('identity.customers.emailNotProvided', 'Email not provided') }}</span>
                            </td>
                            <td>{{ customer.userName || '-' }}</td>
                            <td>{{ customer.mobileNumber || '-' }}</td>
                            <td><span class="identity-verify-badge" [class.verified]="customer.isEmailVerified">{{ verifyLabel(customer.isEmailVerified) }}</span></td>
                            <td><span class="identity-verify-badge" [class.verified]="customer.isMobileVerified">{{ verifyLabel(customer.isMobileVerified) }}</span></td>
                            <td><span class="identity-status" [class.attention]="customerEffectiveStatus(customer) !== 'Active'">{{ statusLabel(customerEffectiveStatus(customer)) }}</span></td>
                            <td>{{ formatDate(customer.lastLoginOnUtc) }}</td>
                            <td>{{ formatDate(customer.createdOnUtc) }}</td>
                            <td class="identity-actions-cell">
                              @if (customerSecurityUser(customer); as customerUser) {
                                <section class="identity-actions" [attr.aria-label]="t('identity.users.userActions', 'User actions')">
                                  <button type="button" class="amenity-row-action edit-icon-action" (click)="openCustomerEditor(customer)">{{ t('common.edit', 'Edit') }}</button>
                                  <span class="identity-more-menu">
                                    <button type="button" class="amenity-row-action more-icon-action identity-more-trigger" aria-haspopup="menu" [attr.aria-expanded]="openUserActionMenuId() === customerUser.userId" (click)="toggleUserActionMenu(customerUser.userId, $event)">
                                      {{ t('common.more', 'More') }}
                                    </button>
                                    @if (openUserActionMenuId() === customerUser.userId) {
                                      <span class="identity-more-popover" role="menu" (click)="$event.stopPropagation()">
                                        <button type="button" class="identity-more-close" [attr.aria-label]="t('common.close', 'Close')" (click)="closeUserActionMenu()">X</button>
                                        <button type="button" role="menuitem" (click)="resetPassword(customerUser)">{{ t('identity.action.resetPassword', 'Reset Password') }}</button>
                                        @if (customerUser.status === 'Locked') {
                                          <button type="button" role="menuitem" (click)="unlockUser(customerUser)">{{ t('identity.action.unlock', 'Unlock') }}</button>
                                        } @else {
                                          <button type="button" role="menuitem" class="warn" (click)="lockUser(customerUser)">{{ t('identity.action.lock', 'Lock') }}</button>
                                        }
                                      </span>
                                    }
                                  </span>
                                </section>
                              } @else {
                                <span class="identity-muted">{{ t('identity.customers.noLinkedUser', 'No linked user') }}</span>
                              }
                            </td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="9">
                              <section class="identity-empty-state">{{ t('identity.customers.empty', 'No customer accounts match the current filters.') }}</section>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                  <footer class="identity-list-footer">
                    <span>{{ listSummary(customerTotal(), customerPageNumber(), customerPageSize(), t('identity.count.accounts', 'accounts')) }}</span>
                    <section class="identity-list-pager">
                      <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="customerPageSize()" (ngModelChange)="changeCustomerPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                      <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(customerPageNumber())" (click)="goToCustomerPage(customerPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                      <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: customerPageNumber(), total: pageTotal(customerTotal(), customerPageSize()) }) }}</strong>
                      <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(customerTotal(), customerPageNumber(), customerPageSize())" (click)="goToCustomerPage(customerPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                    </section>
                  </footer>
                </section>
              </section>
            }

            @case ('login-activity') {
              <section class="identity-panel-stack identity-login-activity">
                <header class="identity-role-permission-toolbar identity-activity-toolbar">
                  <section class="identity-toolbar-row identity-activity-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.loginActivity.searchActivity', 'Search Activity') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="activitySearch()" [placeholder]="t('identity.loginActivity.searchPlaceholder', 'Search user, identifier, IP, or device')" (ngModelChange)="activitySearch.set($event)" (keyup.enter)="loadLoginActivity(1)" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('common.status', 'Status') }}</span>
                      <select class="amenity-select" [ngModel]="activityStatus()" (ngModelChange)="activityStatus.set($event); loadLoginActivity(1)">
                        <option value="">{{ t('identity.filter.allStatus', 'All Status') }}</option>
                        @for (status of activityStatuses; track status) {
                          <option [value]="status">{{ statusLabel(status) }}</option>
                        }
                      </select>
                    </label>
                    <section class="identity-catalog-totals identity-activity-totals" [attr.aria-label]="t('identity.loginActivity.totals', 'Login activity totals')">
                      <span><strong>{{ loginActivityTotal() }}</strong> {{ t('identity.count.events', 'events') }}</span>
                      <span><strong>{{ successfulLoginCount() }}</strong> {{ t('identity.count.success', 'success') }}</span>
                      <span><strong>{{ riskyLoginCount() }}</strong> {{ t('identity.count.attention', 'attention') }}</span>
                    </section>
                    <section class="identity-toolbar-actions identity-activity-actions">
                      <button type="button" class="amenity-secondary-button" (click)="resetActivityFilters()">{{ t('common.reset', 'Reset') }}</button>
                      <button type="button" class="amenity-primary-button" (click)="loadLoginActivity(1)">{{ t('common.search', 'Search') }}</button>
                      <span class="identity-export-menu">
                        <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('login-activity')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('login-activity')" (click)="toggleExportMenu('login-activity', $event)">
                          <span class="identity-export-icon" aria-hidden="true"></span>
                          <span>{{ t('identity.users.export', 'Export') }}</span>
                          <span class="identity-export-arrow" aria-hidden="true"></span>
                        </button>
                        @if (isExportMenuOpen('login-activity')) {
                          <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                            <button type="button" role="menuitem" (click)="exportSection('login-activity', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('login-activity', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('login-activity', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                          </span>
                        }
                      </span>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-activity-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-log-grid">
                      <thead><tr>
                        <th [attr.aria-sort]="sortAria(activitySort(), 'when')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(activitySort(), 'when')" [class.desc]="isSortedDesc(activitySort(), 'when')" (click)="setActivitySort('when')">{{ t('identity.column.when', 'When') }}</button></th>
                        <th [attr.aria-sort]="sortAria(activitySort(), 'user')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(activitySort(), 'user')" [class.desc]="isSortedDesc(activitySort(), 'user')" (click)="setActivitySort('user')">{{ t('identity.field.user', 'User') }}</button></th>
                        <th [attr.aria-sort]="sortAria(activitySort(), 'type')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(activitySort(), 'type')" [class.desc]="isSortedDesc(activitySort(), 'type')" (click)="setActivitySort('type')">{{ t('identity.column.type', 'Type') }}</button></th>
                        <th [attr.aria-sort]="sortAria(activitySort(), 'identifier')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(activitySort(), 'identifier')" [class.desc]="isSortedDesc(activitySort(), 'identifier')" (click)="setActivitySort('identifier')">{{ t('identity.column.identifier', 'Identifier') }}</button></th>
                        <th [attr.aria-sort]="sortAria(activitySort(), 'status')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(activitySort(), 'status')" [class.desc]="isSortedDesc(activitySort(), 'status')" (click)="setActivitySort('status')">{{ t('common.status', 'Status') }}</button></th>
                        <th>{{ t('identity.column.failure', 'Failure') }}</th>
                        <th [attr.aria-sort]="sortAria(activitySort(), 'ip')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(activitySort(), 'ip')" [class.desc]="isSortedDesc(activitySort(), 'ip')" (click)="setActivitySort('ip')">{{ t('identity.column.ip', 'IP') }}</button></th>
                        <th [attr.aria-sort]="sortAria(activitySort(), 'device')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(activitySort(), 'device')" [class.desc]="isSortedDesc(activitySort(), 'device')" (click)="setActivitySort('device')">{{ t('identity.column.device', 'Device') }}</button></th>
                      </tr></thead>
                      <tbody>
                        @for (item of sortedLoginActivity(); track item.id) {
                          <tr>
                            <td>{{ formatDate(item.createdOnUtc) }}</td>
                            <td>
                              <strong>{{ item.fullName || item.customerAccountId || '-' }}</strong>
                              <span>{{ item.customerAccountId ? t('identity.context.customerAccount', 'Customer account') : t('identity.context.staffAdminUser', 'Staff/Admin user') }}</span>
                            </td>
                            <td><span class="identity-type-badge">{{ typedValue('loginType', item.loginType) }}</span></td>
                            <td>{{ item.loginIdentifier || '-' }}</td>
                            <td><span class="identity-status" [class.attention]="item.loginStatus !== 'Success'">{{ statusLabel(item.loginStatus) }}</span></td>
                            <td><span class="identity-failure-text" [class.has-failure]="item.failureReason">{{ item.failureReason || '-' }}</span></td>
                            <td><span class="identity-code-text">{{ item.ipAddress || '-' }}</span></td>
                            <td>{{ item.deviceId || '-' }}</td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="8">
                              <section class="identity-empty-state">{{ t('identity.loginActivity.empty', 'No login activity matches the current filters.') }}</section>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                  <footer class="identity-list-footer">
                    <span>{{ listSummary(loginActivityTotal(), activityPageNumber(), activityPageSize(), t('identity.count.events', 'events')) }}</span>
                    <section class="identity-list-pager">
                      <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="activityPageSize()" (ngModelChange)="changeActivityPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                      <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(activityPageNumber())" (click)="goToActivityPage(activityPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                      <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: activityPageNumber(), total: pageTotal(loginActivityTotal(), activityPageSize()) }) }}</strong>
                      <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(loginActivityTotal(), activityPageNumber(), activityPageSize())" (click)="goToActivityPage(activityPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                    </section>
                  </footer>
                </section>
              </section>
            }

            @case ('sessions') {
              <section class="identity-panel-stack identity-active-sessions">
                <header class="identity-role-permission-toolbar identity-session-toolbar">
                  <section class="identity-toolbar-row identity-session-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.sessions.searchSessions', 'Search Sessions') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="sessionSearch()" [placeholder]="t('identity.sessions.searchPlaceholder', 'Search user, IP, or device')" (ngModelChange)="sessionSearch.set($event)" (keyup.enter)="loadSessions(1)" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('common.status', 'Status') }}</span>
                      <select class="amenity-select" [ngModel]="sessionStatus()" (ngModelChange)="sessionStatus.set($event); loadSessions(1)">
                        <option value="">{{ t('identity.filter.allStatus', 'All Status') }}</option>
                        @for (status of sessionStatuses; track status) {
                          <option [value]="status">{{ statusLabel(status) }}</option>
                        }
                      </select>
                    </label>
                    <section class="identity-catalog-totals identity-session-totals" [attr.aria-label]="t('identity.sessions.totals', 'Session totals')">
                      <span><strong>{{ sessionTotal() }}</strong> {{ t('identity.count.sessions', 'sessions') }}</span>
                      <span><strong>{{ activeSessionCount() }}</strong> {{ t('identity.count.active', 'active') }}</span>
                      <span><strong>{{ revokedSessionCount() }}</strong> {{ t('identity.count.revoked', 'revoked') }}</span>
                    </section>
                    <section class="identity-toolbar-actions identity-session-actions">
                      <button type="button" class="amenity-secondary-button" (click)="resetSessionFilters()">{{ t('common.reset', 'Reset') }}</button>
                      <button type="button" class="amenity-primary-button" (click)="loadSessions(1)">{{ t('common.search', 'Search') }}</button>
                      <span class="identity-export-menu">
                        <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('sessions')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('sessions')" (click)="toggleExportMenu('sessions', $event)">
                          <span class="identity-export-icon" aria-hidden="true"></span>
                          <span>{{ t('identity.users.export', 'Export') }}</span>
                          <span class="identity-export-arrow" aria-hidden="true"></span>
                        </button>
                        @if (isExportMenuOpen('sessions')) {
                          <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                            <button type="button" role="menuitem" (click)="exportSection('sessions', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('sessions', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('sessions', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                          </span>
                        }
                      </span>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-session-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-session-grid">
                      <thead><tr>
                        <th [attr.aria-sort]="sortAria(sessionSort(), 'user')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(sessionSort(), 'user')" [class.desc]="isSortedDesc(sessionSort(), 'user')" (click)="setSessionSort('user')">{{ t('identity.field.user', 'User') }}</button></th>
                        <th [attr.aria-sort]="sortAria(sessionSort(), 'type')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(sessionSort(), 'type')" [class.desc]="isSortedDesc(sessionSort(), 'type')" (click)="setSessionSort('type')">{{ t('identity.column.type', 'Type') }}</button></th>
                        <th [attr.aria-sort]="sortAria(sessionSort(), 'status')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(sessionSort(), 'status')" [class.desc]="isSortedDesc(sessionSort(), 'status')" (click)="setSessionSort('status')">{{ t('common.status', 'Status') }}</button></th>
                        <th [attr.aria-sort]="sortAria(sessionSort(), 'started')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(sessionSort(), 'started')" [class.desc]="isSortedDesc(sessionSort(), 'started')" (click)="setSessionSort('started')">{{ t('identity.column.started', 'Started') }}</button></th>
                        <th [attr.aria-sort]="sortAria(sessionSort(), 'lastActivity')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(sessionSort(), 'lastActivity')" [class.desc]="isSortedDesc(sessionSort(), 'lastActivity')" (click)="setSessionSort('lastActivity')">{{ t('identity.column.lastActivity', 'Last Activity') }}</button></th>
                        <th [attr.aria-sort]="sortAria(sessionSort(), 'expires')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(sessionSort(), 'expires')" [class.desc]="isSortedDesc(sessionSort(), 'expires')" (click)="setSessionSort('expires')">{{ t('identity.column.expires', 'Expires') }}</button></th>
                        <th [attr.aria-sort]="sortAria(sessionSort(), 'ip')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(sessionSort(), 'ip')" [class.desc]="isSortedDesc(sessionSort(), 'ip')" (click)="setSessionSort('ip')">{{ t('identity.column.ip', 'IP') }}</button></th>
                        <th>{{ t('common.actions', 'Actions') }}</th>
                      </tr></thead>
                      <tbody>
                        @for (session of sortedSessions(); track session.sessionId) {
                          <tr>
                            <td>
                              <strong>{{ session.fullName || session.customerAccountId || '-' }}</strong>
                              <span>{{ session.customerAccountId ? t('identity.context.customerSession', 'Customer session') : t('identity.context.staffAdminSession', 'Staff/Admin session') }}</span>
                            </td>
                            <td><span class="identity-type-badge">{{ typedValue('sessionType', session.sessionType) }}</span></td>
                            <td><span class="identity-status" [class.attention]="session.status !== 'Active'">{{ statusLabel(session.status) }}</span></td>
                            <td>{{ formatDate(session.startedOnUtc) }}</td>
                            <td>{{ formatDate(session.lastActivityOnUtc) }}</td>
                            <td>{{ formatDate(session.expiresOnUtc) }}</td>
                            <td><span class="identity-code-text">{{ session.ipAddress || '-' }}</span></td>
                            <td>
                              <button type="button" class="amenity-row-action warn" [disabled]="session.status !== 'Active'" (click)="revokeSession(session)">{{ t('identity.action.revoke', 'Revoke') }}</button>
                            </td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="8">
                              <section class="identity-empty-state">{{ t('identity.sessions.empty', 'No active sessions match the current filters.') }}</section>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                  <footer class="identity-list-footer">
                    <span>{{ listSummary(sessionTotal(), sessionPageNumber(), sessionPageSize(), t('identity.count.sessions', 'sessions')) }}</span>
                    <section class="identity-list-pager">
                      <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="sessionPageSize()" (ngModelChange)="changeSessionPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                      <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(sessionPageNumber())" (click)="goToSessionPage(sessionPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                      <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: sessionPageNumber(), total: pageTotal(sessionTotal(), sessionPageSize()) }) }}</strong>
                      <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(sessionTotal(), sessionPageNumber(), sessionPageSize())" (click)="goToSessionPage(sessionPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                    </section>
                  </footer>
                </section>
              </section>
            }

            @case ('audit') {
              <section class="identity-panel-stack identity-login-activity identity-audit-logs">
                <header class="identity-role-permission-toolbar identity-activity-toolbar">
                  <section class="identity-toolbar-row identity-activity-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.audit.searchAudit', 'Search Audit') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="auditSearch()" [placeholder]="t('identity.audit.searchPlaceholder', 'Search actor, entity, hotel, or IP')" (ngModelChange)="auditSearch.set($event)" (keyup.enter)="loadAudit(1)" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.column.action', 'Action') }}</span>
                      <input class="amenity-input" [ngModel]="auditAction()" [placeholder]="t('identity.audit.actionPlaceholder', 'Filter action')" (ngModelChange)="auditAction.set($event)" (keyup.enter)="loadAudit(1)" />
                    </label>
                    <section class="identity-catalog-totals identity-activity-totals" [attr.aria-label]="t('identity.audit.totals', 'Audit log totals')">
                      <span><strong>{{ auditTotal() }}</strong> {{ t('identity.count.events', 'events') }}</span>
                      <span><strong>{{ auditActionCount() }}</strong> {{ t('identity.count.actions', 'actions') }}</span>
                      <span><strong>{{ hotelScopedAuditCount() }}</strong> {{ t('identity.count.hotelScoped', 'hotel scoped') }}</span>
                    </section>
                    <section class="identity-toolbar-actions identity-activity-actions">
                      <button type="button" class="amenity-secondary-button" (click)="resetAuditFilters()">{{ t('common.reset', 'Reset') }}</button>
                      <button type="button" class="amenity-primary-button" (click)="loadAudit(1)">{{ t('common.search', 'Search') }}</button>
                      <span class="identity-export-menu">
                        <button type="button" class="amenity-secondary-button identity-export-trigger" [disabled]="exporting() || !canExportSection('audit')" aria-haspopup="menu" [attr.aria-expanded]="isExportMenuOpen('audit')" (click)="toggleExportMenu('audit', $event)">
                          <span class="identity-export-icon" aria-hidden="true"></span>
                          <span>{{ t('identity.users.export', 'Export') }}</span>
                          <span class="identity-export-arrow" aria-hidden="true"></span>
                        </button>
                        @if (isExportMenuOpen('audit')) {
                          <span class="identity-export-popover" role="menu" (click)="$event.stopPropagation()">
                            <button type="button" role="menuitem" (click)="exportSection('audit', 'Excel')">{{ t('identity.users.exportExcel', 'Export to Excel') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('audit', 'Pdf')">{{ t('identity.users.exportPdf', 'Export to Pdf') }}</button>
                            <button type="button" role="menuitem" (click)="exportSection('audit', 'Csv')">{{ t('identity.users.exportCsv', 'Export to Csv') }}</button>
                          </span>
                        }
                      </span>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-activity-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-log-grid identity-audit-grid">
                      <thead><tr>
                        <th [attr.aria-sort]="sortAria(auditSort(), 'when')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(auditSort(), 'when')" [class.desc]="isSortedDesc(auditSort(), 'when')" (click)="setAuditSort('when')">{{ t('identity.column.when', 'When') }}</button></th>
                        <th [attr.aria-sort]="sortAria(auditSort(), 'actor')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(auditSort(), 'actor')" [class.desc]="isSortedDesc(auditSort(), 'actor')" (click)="setAuditSort('actor')">{{ t('identity.column.actor', 'Actor') }}</button></th>
                        <th [attr.aria-sort]="sortAria(auditSort(), 'action')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(auditSort(), 'action')" [class.desc]="isSortedDesc(auditSort(), 'action')" (click)="setAuditSort('action')">{{ t('identity.column.action', 'Action') }}</button></th>
                        <th [attr.aria-sort]="sortAria(auditSort(), 'entity')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(auditSort(), 'entity')" [class.desc]="isSortedDesc(auditSort(), 'entity')" (click)="setAuditSort('entity')">{{ t('identity.column.entity', 'Entity') }}</button></th>
                        <th>{{ t('identity.column.entityId', 'Entity Id') }}</th>
                        <th>{{ t('identity.column.details', 'Details') }}</th>
                        <th [attr.aria-sort]="sortAria(auditSort(), 'hotel')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(auditSort(), 'hotel')" [class.desc]="isSortedDesc(auditSort(), 'hotel')" (click)="setAuditSort('hotel')">{{ t('identity.column.hotel', 'Hotel') }}</button></th>
                        <th [attr.aria-sort]="sortAria(auditSort(), 'ip')"><button type="button" class="amenity-sort-button identity-sort-button" [class.asc]="isSortedAsc(auditSort(), 'ip')" [class.desc]="isSortedDesc(auditSort(), 'ip')" (click)="setAuditSort('ip')">{{ t('identity.column.ip', 'IP') }}</button></th>
                      </tr></thead>
                      <tbody>
                        @for (audit of sortedAuditLogs(); track audit.auditLogId) {
                          <tr>
                            <td>{{ formatDate(audit.createdOnUtc) }}</td>
                            <td>
                              <strong>{{ audit.actorName || audit.actorUserId || '-' }}</strong>
                              <span>{{ audit.actorUserId ? t('identity.context.userAction', 'User action') : t('identity.context.systemEvent', 'System event') }}</span>
                            </td>
                            <td><span class="identity-type-badge">{{ audit.action }}</span></td>
                            <td>
                              <strong>{{ audit.entityName }}</strong>
                              <span>{{ audit.correlationId ? t('identity.audit.correlation', 'Correlation: {id}', { id: audit.correlationId }) : t('identity.audit.trackedChange', 'Tracked change') }}</span>
                            </td>
                            <td><span class="identity-code-text">{{ audit.entityId || '-' }}</span></td>
                            <td><span class="identity-audit-detail">{{ auditDetail(audit) }}</span></td>
                            <td>{{ audit.hotelName || '-' }}</td>
                            <td><span class="identity-code-text">{{ audit.ipAddress || '-' }}</span></td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="8">
                              <section class="identity-empty-state">{{ t('identity.audit.empty', 'No audit logs match the current filters.') }}</section>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                  <footer class="identity-list-footer">
                    <span>{{ listSummary(auditTotal(), auditPageNumber(), auditPageSize(), t('identity.count.events', 'events')) }}</span>
                    <section class="identity-list-pager">
                      <label><span>{{ t('identity.users.rowsPerPage', 'Rows') }}</span><select class="amenity-select" [ngModel]="auditPageSize()" (ngModelChange)="changeAuditPageSize($event)">@for (size of tablePageSizeOptions(); track size) { <option [ngValue]="size">{{ size }}</option> }</select></label>
                      <button type="button" class="amenity-secondary-button" [disabled]="isFirstPage(auditPageNumber())" (click)="goToAuditPage(auditPageNumber() - 1)">{{ t('common.previous', 'Previous') }}</button>
                      <strong>{{ t('identity.users.pageOf', 'Page {page} of {total}', { page: auditPageNumber(), total: pageTotal(auditTotal(), auditPageSize()) }) }}</strong>
                      <button type="button" class="amenity-secondary-button" [disabled]="isLastPage(auditTotal(), auditPageNumber(), auditPageSize())" (click)="goToAuditPage(auditPageNumber() + 1)">{{ t('common.next', 'Next') }}</button>
                    </section>
                  </footer>
                </section>
              </section>
            }
          }
        </section>
      </section>

      @if (userConfirmDialog(); as dialog) {
        <section class="identity-modal-backdrop" role="presentation" (click)="closeUserConfirmDialog()">
          <section class="identity-confirm-modal" role="dialog" aria-modal="true" [attr.aria-label]="userConfirmTitle(dialog)" (click)="$event.stopPropagation()">
            <header>
              <section>
                <span>{{ t('identity.users.confirmAction', 'Confirm Action') }}</span>
                <h4>{{ userConfirmTitle(dialog) }}</h4>
              </section>
              <button type="button" class="identity-modal-close" [attr.aria-label]="t('common.close', 'Close')" (click)="closeUserConfirmDialog()">X</button>
            </header>

            <section class="identity-confirm-body">
              <p>{{ userConfirmMessage(dialog) }}</p>
              <section class="identity-confirm-user">
                <strong>{{ dialog.user.fullName }}</strong>
                <span>{{ dialog.user.email || dialog.user.userName || '-' }}</span>
              </section>

              @if (dialog.action === 'reset-password') {
                <label class="amenity-field identity-confirm-password">
                  <span>{{ t('identity.field.temporaryPasswordRequired', 'Temporary Password *') }}</span>
                  <input class="amenity-input" type="password" [ngModel]="userConfirmPassword()" (ngModelChange)="userConfirmPassword.set($event)" autocomplete="new-password" />
                </label>
              }

              @if (dialog.action === 'lock') {
                <label class="amenity-field identity-confirm-reason">
                  <span>{{ t('identity.field.lockReasonRequired', 'Lock Reason *') }}</span>
                  <textarea class="amenity-input" rows="3" [ngModel]="userConfirmReason()" (ngModelChange)="userConfirmReason.set($event)" [placeholder]="t('identity.placeholder.lockReason', 'Reason shown in audit log')"></textarea>
                </label>
              }

              @if (userConfirmError()) {
                <section class="identity-confirm-error">{{ userConfirmError() }}</section>
              }
            </section>

            <footer>
              <button type="button" class="amenity-cancel-button" [disabled]="userConfirmSaving()" (click)="closeUserConfirmDialog()">{{ t('common.cancel', 'Cancel') }}</button>
              <button type="button" class="amenity-primary-button" [class.warn]="dialog.action === 'lock'" [disabled]="userConfirmSaving() || (dialog.action === 'reset-password' && !userConfirmPassword().trim()) || (dialog.action === 'lock' && !userConfirmReason().trim())" (click)="confirmUserAction()">
                {{ userConfirmButtonLabel(dialog) }}
              </button>
            </footer>
          </section>
        </section>
      }
    </section>
  `,
  styles: [`:host { display: contents; }`],
})
export class IdentityAccessPageComponent implements OnInit {
  private readonly identity = inject(IdentityAccessService);
  private readonly translations = inject(TranslationService);
  private readonly auth = inject(AuthService);
  private readonly listPreferences = inject(ListPreferencesService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly shellTabStrip = inject(ShellTabStripService);

  readonly tabs: IdentityTabGroupItem[] = [
    { id: 'users', labelKey: 'identity.tab.users', label: 'Users', defaultTab: 'users' },
    { id: 'roles-permissions', labelKey: 'identity.tab.rolesPermissions', label: 'Roles & Permissions', defaultTab: 'roles' },
    { id: 'hotel-access', labelKey: 'identity.tab.hotelAccess', label: 'Hotel Access', defaultTab: 'hotel-access' },
    { id: 'staff-profiles', labelKey: 'identity.tab.staffProfiles', label: 'Staff Profiles', defaultTab: 'staff-profiles' },
    { id: 'sessions', labelKey: 'identity.tab.sessions', label: 'Sessions', defaultTab: 'sessions' },
    { id: 'audit', labelKey: 'identity.tab.auditLogs', label: 'Audit Logs', defaultTab: 'audit' },
  ];
  readonly userTabs: IdentityTabItem[] = [
    { id: 'users', labelKey: 'identity.tab.users', label: 'Users' },
    { id: 'customers', labelKey: 'identity.tab.customerAccounts', label: 'Customer Accounts' },
  ];
  readonly rolePermissionTabs: IdentityTabItem[] = [
    { id: 'roles', labelKey: 'identity.tab.roles', label: 'Roles' },
    { id: 'permissions', labelKey: 'identity.tab.permissions', label: 'Permissions' },
    { id: 'role-permissions', labelKey: 'identity.tab.rolePermissions', label: 'Role Permissions' },
    { id: 'menu-permissions', labelKey: 'identity.tab.menuPermissions', label: 'Menu Permissions' },
  ];
  readonly sessionTabs: IdentityTabItem[] = [
    { id: 'sessions', labelKey: 'identity.tab.activeSessions', label: 'Active Sessions' },
    { id: 'login-activity', labelKey: 'identity.tab.loginActivity', label: 'Login Activity' },
  ];
  readonly userTypes = ['SuperAdmin', 'Owner', 'HotelAdmin', 'Manager', 'Staff', 'Customer', 'ApiClient'];
  readonly userStatuses = ['Active', 'Inactive', 'Locked', 'Pending', 'Blocked'];
  readonly customerStatuses = ['Active', 'Inactive', 'Locked', 'Blocked'];
  readonly activityStatuses = ['Success', 'Failed', 'Locked', 'Blocked'];
  readonly sessionStatuses = ['Active', 'Expired', 'Revoked'];
  readonly menuFlags: MenuPermissionFlag[] = ['canView', 'canAdd', 'canEdit', 'canDelete', 'canApprove', 'canExport'];

  readonly activeTab = signal<IdentityTab>('users');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly exporting = signal(false);
  readonly userConfirmSaving = signal(false);
  readonly error = signal('');
  readonly toast = signal('');

  readonly users = signal<SecurityUser[]>([]);
  readonly hotelAccessUserOptions = signal<SecurityUser[]>([]);
  readonly userTotal = signal(0);
  readonly activeUsersTotal = signal(0);
  readonly lockedUsersTotal = signal(0);
  readonly failedLoginsTodayTotal = signal(0);
  readonly activeSessionsTotal = signal(0);
  readonly userPageNumber = signal(1);
  readonly userPageSize = signal(this.listPreferences.getRowsPerPage(50));
  readonly userSort = signal<UserSort>({ column: 'fullName', direction: 'asc' });
  readonly roles = signal<SecurityRole[]>([]);
  readonly rolePageNumber = signal(1);
  readonly rolePageSize = signal(this.listPreferences.getRowsPerPage(10));
  readonly roleSort = signal<TableSort<RoleSortColumn>>({ column: 'roleName', direction: 'asc' });
  readonly permissions = signal<Permission[]>([]);
  readonly permissionPageNumber = signal(1);
  readonly permissionPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly permissionSort = signal<TableSort<PermissionSortColumn>>({ column: 'moduleName', direction: 'asc' });
  readonly rolePermissions = signal<Permission[]>([]);
  readonly rolePermissionPageNumber = signal(1);
  readonly rolePermissionPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly rolePermissionSort = signal<TableSort<PermissionSortColumn>>({ column: 'moduleName', direction: 'asc' });
  readonly menus = signal<MenuPermission[]>([]);
  readonly roleMenus = signal<MenuPermission[]>([]);
  readonly menuPageNumber = signal(1);
  readonly menuPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly menuSort = signal<TableSort<MenuSortColumn>>({ column: 'menu', direction: 'asc' });
  readonly hotelAccess = signal<HotelAccess[]>([]);
  readonly hotelAccessPageNumber = signal(1);
  readonly hotelAccessPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly hotelAccessSort = signal<TableSort<HotelSortColumn>>({ column: 'hotelName', direction: 'asc' });
  readonly staffProfilePageNumber = signal(1);
  readonly staffProfilePageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly staffProfileSort = signal<TableSort<StaffProfileSortColumn>>({ column: 'hotelName', direction: 'asc' });
  readonly customerAccounts = signal<CustomerAccount[]>([]);
  readonly customerTotal = signal(0);
  readonly customerPageNumber = signal(1);
  readonly customerPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly customerSort = signal<TableSort<CustomerSortColumn>>({ column: 'created', direction: 'desc' });
  readonly loginActivity = signal<LoginActivity[]>([]);
  readonly loginActivityTotal = signal(0);
  readonly activityPageNumber = signal(1);
  readonly activityPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly activitySort = signal<TableSort<ActivitySortColumn>>({ column: 'when', direction: 'desc' });
  readonly sessions = signal<UserSession[]>([]);
  readonly sessionTotal = signal(0);
  readonly sessionPageNumber = signal(1);
  readonly sessionPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly sessionSort = signal<TableSort<SessionSortColumn>>({ column: 'started', direction: 'desc' });
  readonly auditLogs = signal<AuditLog[]>([]);
  readonly auditTotal = signal(0);
  readonly auditPageNumber = signal(1);
  readonly auditPageSize = signal(this.listPreferences.getRowsPerPage(25));
  readonly auditSort = signal<TableSort<AuditSortColumn>>({ column: 'when', direction: 'desc' });

  readonly userSearch = signal('');
  readonly userTypeFilter = signal('');
  readonly userStatusFilter = signal('');
  readonly userPageSizeOptions = computed(() => pageSizeOptions(this.userPageSize()));
  readonly tablePageSizeOptions = computed(() => pageSizeOptions(this.listPreferences.getRowsPerPage(25)));
  readonly customerSearch = signal('');
  readonly customerStatus = signal('');
  readonly activitySearch = signal('');
  readonly activityStatus = signal('');
  readonly sessionSearch = signal('');
  readonly sessionStatus = signal('');
  readonly auditSearch = signal('');
  readonly auditAction = signal('');
  readonly permissionSearch = signal('');
  readonly rolePermissionSearch = signal('');
  readonly menuPermissionSearch = signal('');
  readonly rolePermissionRoleId = signal<number | null>(null);
  readonly copyPermissionRoleId = signal<number | null>(null);
  readonly menuPermissionRoleId = signal<number | null>(null);
  readonly hotelAccessUserId = signal('');
  readonly openUserActionMenuId = signal<string | null>(null);
  readonly userExportMenuOpen = signal(false);
  readonly exportMenuOpen = signal<ExportSection | null>(null);
  readonly userConfirmDialog = signal<UserConfirmDialog | null>(null);
  readonly userConfirmPassword = signal('');
  readonly userConfirmReason = signal('');
  readonly userConfirmError = signal('');
  readonly userEditorOpen = signal(false);
  readonly editingUserId = signal<string | null>(null);
  readonly editingCustomerUser = signal(false);
  readonly editingRoleId = signal<number | null>(null);
  private initialized = false;

  userDraft: SecurityUserSaveRequest = this.emptyUserDraft();
  roleDraft: SecurityRoleSaveRequest = this.emptyRoleDraft();

  readonly allPermissionGroups = computed(() => this.groupPermissions(this.permissions()));
  readonly availableUserTypes = computed(() => this.userTypes.filter(type => this.canManageUserType(type)));
  readonly visiblePermissions = computed(() => this.filterPermissions(this.permissions(), this.permissionSearch()));
  readonly sortedPermissions = computed(() => this.sortPermissions(this.visiblePermissions(), this.permissionSort()));
  readonly pagedPermissions = computed(() => this.pageItems(this.sortedPermissions(), this.permissionPageNumber(), this.permissionPageSize()));
  readonly visiblePermissionGroups = computed(() => this.groupPermissions(this.pagedPermissions()));
  readonly visiblePermissionCount = computed(() => this.visiblePermissions().length);
  readonly rolePermissionGroups = computed(() => this.groupPermissions(this.rolePermissions()));
  readonly sortedUsers = computed(() => this.sortUsers(this.users(), this.userSort()));
  readonly userTotalPages = computed(() => Math.max(1, Math.ceil(this.userTotal() / this.userPageSize())));
  readonly userPageStart = computed(() => this.userTotal() === 0 ? 0 : (this.userPageNumber() - 1) * this.userPageSize() + 1);
  readonly userPageEnd = computed(() => Math.min(this.userTotal(), this.userPageNumber() * this.userPageSize()));
  readonly hasUserFilters = computed(() => !!this.userSearch().trim() || !!this.userTypeFilter() || !!this.userStatusFilter());
  readonly isFirstUserPage = computed(() => this.userPageNumber() <= 1);
  readonly isLastUserPage = computed(() => this.userPageNumber() >= this.userTotalPages());
  readonly sortedRoles = computed(() => this.sortRoles(this.roles(), this.roleSort()));
  readonly pagedRoles = computed(() => this.pageItems(this.sortedRoles(), this.rolePageNumber(), this.rolePageSize()));
  readonly visibleRolePermissions = computed(() => this.filterPermissions(this.rolePermissions(), this.rolePermissionSearch()));
  readonly sortedRolePermissions = computed(() => this.sortPermissions(this.visibleRolePermissions(), this.rolePermissionSort()));
  readonly pagedRolePermissions = computed(() => this.pageItems(this.sortedRolePermissions(), this.rolePermissionPageNumber(), this.rolePermissionPageSize()));
  readonly visibleRolePermissionGroups = computed(() => this.groupPermissions(this.pagedRolePermissions()));
  readonly selectedRolePermissionCount = computed(() => this.rolePermissions().filter(permission => permission.canAccess).length);
  readonly rolePermissionTotalCount = computed(() => this.rolePermissions().length);
  readonly menuRows = computed(() => this.flattenMenus(this.roleMenus()));
  readonly filteredMenuRows = computed(() => this.filterMenuRows(this.menuRows(), this.menuPermissionSearch()));
  readonly sortedMenuRows = computed(() => this.sortMenuRows(this.filteredMenuRows(), this.menuSort()));
  readonly effectiveMenuPageNumber = computed(() => this.clampPage(this.menuPageNumber(), this.filteredMenuRows().length, this.menuPageSize()));
  readonly visibleMenuRows = computed(() => this.pageItems(this.sortedMenuRows(), this.effectiveMenuPageNumber(), this.menuPageSize()));
  readonly grantedMenuActionCount = computed(() => this.menuRows().reduce((total, row) => total + this.selectedMenuFlagCount(row.node), 0));
  readonly menuActionTotalCount = computed(() => this.menuRows().length * this.menuFlags.length);
  readonly hotelAccessUsers = computed(() => this.sortUsers(this.hotelAccessUserOptions(), { column: 'fullName', direction: 'asc' }));
  readonly selectedHotelAccessUser = computed(() => this.hotelAccessUsers().find(user => user.userId === this.hotelAccessUserId()) ?? null);
  readonly sortedHotelAccess = computed(() => this.sortHotelAccess(this.hotelAccess(), this.hotelAccessSort()));
  readonly visibleHotelAccess = computed(() => this.pageItems(this.sortedHotelAccess(), this.hotelAccessPageNumber(), this.hotelAccessPageSize()));
  readonly staffProfiles = computed(() => this.hotelAccess().filter(hotel => hotel.canAccessHotel));
  readonly sortedStaffProfiles = computed(() => this.sortStaffProfiles(this.staffProfiles(), this.staffProfileSort()));
  readonly visibleStaffProfiles = computed(() => this.pageItems(this.sortedStaffProfiles(), this.staffProfilePageNumber(), this.staffProfilePageSize()));
  readonly accessibleHotelCount = computed(() => this.hotelAccess().filter(hotel => hotel.canAccessHotel).length);
  readonly primaryHotelName = computed(() => this.hotelAccess().find(hotel => hotel.isPrimaryHotel)?.hotelName ?? '');
  readonly completedStaffProfileCount = computed(() => this.staffProfiles().filter(hotel => !!hotel.employeeId || !!hotel.departmentName || !!hotel.designation).length);
  readonly sortedCustomerAccounts = computed(() => this.sortCustomerAccounts(this.customerAccounts(), this.customerSort()));
  readonly emailVerifiedCustomerCount = computed(() => this.customerAccounts().filter(customer => customer.isEmailVerified).length);
  readonly mobileVerifiedCustomerCount = computed(() => this.customerAccounts().filter(customer => customer.isMobileVerified).length);
  readonly sortedLoginActivity = computed(() => this.sortLoginActivity(this.loginActivity(), this.activitySort()));
  readonly successfulLoginCount = computed(() => this.loginActivity().filter(item => item.loginStatus === 'Success').length);
  readonly riskyLoginCount = computed(() => this.loginActivity().filter(item => item.loginStatus !== 'Success').length);
  readonly sortedSessions = computed(() => this.sortSessions(this.sessions(), this.sessionSort()));
  readonly activeSessionCount = computed(() => this.sessions().filter(session => session.status === 'Active').length);
  readonly revokedSessionCount = computed(() => this.sessions().filter(session => session.status === 'Revoked').length);
  readonly sortedAuditLogs = computed(() => this.sortAuditLogs(this.auditLogs(), this.auditSort()));
  readonly auditActionCount = computed(() => new Set(this.auditLogs().map(audit => audit.action)).size);
  readonly hotelScopedAuditCount = computed(() => this.auditLogs().filter(audit => audit.hotelId || audit.hotelName).length);

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () => this.tabs,
      tabId: tab => `identity-access-${tab.id}`,
      tabLabel: tab => this.tabLabel(tab),
      isActive: tab => this.activeTabGroup() === tab.id,
      select: tab => this.setActiveTabGroup(tab),
    });

    effect(() => {
      const rowsPerPage = normalizeRowsPerPage(this.listPreferences.rowsPerPage());
      untracked(() => this.applyPreferredRowsPerPage(rowsPerPage));
    });
  }

  ngOnInit() {
    this.initialized = true;
    this.loadUsers();
    this.loadHotelAccessUserOptions();
    this.loadSummaryCards();
    this.loadRoles();
    this.loadPermissions();
    this.loadMenus();
  }

  @HostListener('document:click')
  closeUserActionMenuOnDocumentClick() {
    this.closeUserActionMenu();
    this.closeUserExportMenu();
    this.closeExportMenu();
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  tabLabel(tab: { labelKey: string; label: string }) {
    return this.t(tab.labelKey, tab.label);
  }

  pageTitle() {
    const title = this.t('identity.title', 'Users & Security');
    return title === 'USER & SECURITY' || title === 'User & Security' ? 'Users & Security' : title;
  }

  tabsAriaLabel() {
    const label = this.t('identity.tabs.aria', 'Users and Security');
    return label === 'User and Security' ? 'Users and Security' : label;
  }

  activeTabGroup(): IdentityTabGroup {
    const tab = this.activeTab();
    if (this.userTabs.some(item => item.id === tab)) return 'users';
    if (this.rolePermissionTabs.some(item => item.id === tab)) return 'roles-permissions';
    if (this.sessionTabs.some(item => item.id === tab)) return 'sessions';
    if (tab === 'hotel-access') return 'hotel-access';
    if (tab === 'staff-profiles') return 'staff-profiles';
    if (tab === 'audit') return 'audit';
    return 'users';
  }

  userTypeLabel(value?: string | null) {
    return this.t(`identity.userType.${enumKey(value)}`, readableValue(value));
  }

  userEditorTypeOptions() {
    if (this.editingCustomerUser()) {
      return ['Customer'];
    }

    return this.availableUserTypes();
  }

  customerDisplayName(customer: CustomerAccount) {
    return customer.fullName || customer.email || customer.mobileNumber || customer.customerAccountId;
  }

  customerEffectiveStatus(customer: CustomerAccount) {
    return customer.userStatus || customer.status;
  }

  customerSecurityUser(customer: CustomerAccount): SecurityUser | null {
    if (!customer.userId || customer.hasLinkedUser === false) return null;

    return {
      userId: customer.userId,
      fullName: this.customerDisplayName(customer),
      userName: customer.userName || customer.userMobileNumber || customer.userEmail || '',
      email: customer.userEmail || '',
      mobileNumber: customer.userMobileNumber || customer.mobileNumber,
      userType: customer.userType || 'Customer',
      status: this.customerEffectiveStatus(customer),
      lastLoginOnUtc: customer.lastLoginOnUtc,
      isMfaEnabled: !!customer.isMfaEnabled,
      accessFailedCount: customer.accessFailedCount ?? 0,
      passwordChangedOnUtc: customer.passwordChangedOnUtc,
      createdOnUtc: customer.createdOnUtc,
      lastActivityOnUtc: customer.lastActivityOnUtc,
      lockoutEndUtc: customer.lockoutEndUtc,
      roles: customer.roles || 'Customer',
    };
  }

  private canManageUserType(userType: string) {
    if (this.isSuperAdminActor()) return true;
    return this.userTypeSecurityRank(userType) < this.actorSecurityRank();
  }

  private actorSecurityRank() {
    const user = this.auth.currentUser();
    if (!user) return Number.MAX_SAFE_INTEGER;

    return Math.max(
      this.userTypeSecurityRank(user.userType),
      ...user.roleCodes.map(roleCode => this.roleCodeSecurityRank(roleCode)),
      ...user.roles.map(role => this.roleNameSecurityRank(role))
    );
  }

  private isSuperAdminActor() {
    const user = this.auth.currentUser();
    if (!user) return true;

    return this.userTypeSecurityRank(user.userType) >= 1000 ||
      user.roleCodes.some(roleCode => this.roleCodeSecurityRank(roleCode) >= 1000) ||
      user.roles.some(role => this.roleNameSecurityRank(role) >= 1000);
  }

  private userTypeSecurityRank(userType?: string | null) {
    switch (hierarchyToken(userType)) {
      case 'SUPERADMIN': return 1000;
      case 'OWNER': return 900;
      case 'HOTELADMIN':
      case 'APICLIENT': return 800;
      case 'MANAGER': return 700;
      case 'STAFF': return 300;
      case 'CUSTOMER': return 0;
      default: return 0;
    }
  }

  private roleCodeSecurityRank(roleCode?: string | null) {
    switch (hierarchyToken(roleCode)) {
      case 'SUPERADMIN': return 1000;
      case 'OWNER': return 900;
      case 'HOTELADMIN': return 800;
      case 'GENERALMANAGER': return 700;
      case 'ACCOUNTANT': return 600;
      case 'RESERVATIONSTAFF': return 550;
      case 'FRONTDESK': return 500;
      case 'HOUSEKEEPINGSUPERVISOR':
      case 'MAINTENANCESUPERVISOR': return 450;
      case 'HOUSEKEEPINGSTAFF':
      case 'MAINTENANCESTAFF': return 350;
      case 'STAFF': return 300;
      case 'CUSTOMER': return 0;
      default: return 0;
    }
  }

  private roleNameSecurityRank(roleName?: string | null) {
    return hierarchyToken(roleName) === 'ADMIN' ? 1000 : this.roleCodeSecurityRank(roleName);
  }

  statusLabel(value?: string | null) {
    const fallback = readableValue(value);
    const masterKey = `master.value.${dashKey(value)}`;
    const masterValue = this.translations.translate(masterKey);
    if (masterValue !== masterKey) {
      return masterValue;
    }

    return this.t(`identity.status.${enumKey(value)}`, fallback);
  }

  setUserSort(column: UserSortColumn) {
    const current = this.userSort();
    const direction: SortDirection = current.column === column && current.direction === 'asc' ? 'desc' : 'asc';
    this.userSort.set({ column, direction });
  }

  isUserSortedAsc(column: UserSortColumn) {
    const current = this.userSort();
    return current.column === column && current.direction === 'asc';
  }

  isUserSortedDesc(column: UserSortColumn) {
    const current = this.userSort();
    return current.column === column && current.direction === 'desc';
  }

  userSortAria(column: UserSortColumn) {
    const current = this.userSort();
    if (current.column !== column) return null;
    return current.direction === 'asc' ? 'ascending' : 'descending';
  }

  setRoleSort(column: RoleSortColumn) {
    this.roleSort.update(sort => this.nextSort(sort, column));
  }

  setPermissionSort(column: PermissionSortColumn | string) {
    this.permissionSort.update(sort => this.nextSort(sort, column as PermissionSortColumn));
    this.permissionPageNumber.set(1);
  }

  setRolePermissionSort(column: PermissionSortColumn | string) {
    this.rolePermissionSort.update(sort => this.nextSort(sort, column as PermissionSortColumn));
    this.rolePermissionPageNumber.set(1);
  }

  setMenuSort(column: MenuSortColumn) {
    this.menuSort.update(sort => this.nextSort(sort, column));
    this.menuPageNumber.set(1);
  }

  setHotelAccessSort(column: HotelSortColumn) {
    this.hotelAccessSort.update(sort => this.nextSort(sort, column));
    this.hotelAccessPageNumber.set(1);
  }

  setStaffProfileSort(column: StaffProfileSortColumn) {
    this.staffProfileSort.update(sort => this.nextSort(sort, column));
    this.staffProfilePageNumber.set(1);
  }

  setCustomerSort(column: CustomerSortColumn) {
    this.customerSort.update(sort => this.nextSort(sort, column));
  }

  setActivitySort(column: ActivitySortColumn) {
    this.activitySort.update(sort => this.nextSort(sort, column));
  }

  setSessionSort(column: SessionSortColumn) {
    this.sessionSort.update(sort => this.nextSort(sort, column));
  }

  setAuditSort(column: AuditSortColumn) {
    this.auditSort.update(sort => this.nextSort(sort, column));
  }

  isSortedAsc<TColumn extends string>(sort: TableSort<TColumn>, column: TColumn) {
    return sort.column === column && sort.direction === 'asc';
  }

  isSortedDesc<TColumn extends string>(sort: TableSort<TColumn>, column: TColumn) {
    return sort.column === column && sort.direction === 'desc';
  }

  sortAria<TColumn extends string>(sort: TableSort<TColumn>, column: TColumn) {
    if (sort.column !== column) return null;
    return sort.direction === 'asc' ? 'ascending' : 'descending';
  }

  userListSummary() {
    if (this.userTotal() === 0) {
      return this.hasUserFilters()
        ? this.t('identity.users.noFilteredUsers', 'No users match the current filters.')
        : this.t('identity.users.noUsers', 'No users to display.');
    }

    return this.t('identity.users.showingRange', 'Showing {start}-{end} of {total} users', {
      start: this.userPageStart(),
      end: this.userPageEnd(),
      total: this.userTotal(),
    });
  }

  listSummary(total: number, pageNumber: number, pageSize: number, itemLabel: string) {
    if (total === 0) {
      return this.t('identity.list.noItems', 'No {items} to display.', { items: itemLabel });
    }

    return this.t('identity.list.showingRange', 'Showing {start}-{end} of {total} {items}', {
      start: this.pageStart(total, pageNumber, pageSize),
      end: this.pageEnd(total, pageNumber, pageSize),
      total,
      items: itemLabel,
    });
  }

  pageStart(total: number, pageNumber: number, pageSize: number) {
    return total === 0 ? 0 : (pageNumber - 1) * pageSize + 1;
  }

  pageEnd(total: number, pageNumber: number, pageSize: number) {
    return Math.min(total, pageNumber * pageSize);
  }

  pageTotal(total: number, pageSize: number) {
    return Math.max(1, Math.ceil(total / pageSize));
  }

  isFirstPage(pageNumber: number) {
    return pageNumber <= 1;
  }

  isLastPage(total: number, pageNumber: number, pageSize: number) {
    return pageNumber >= this.pageTotal(total, pageSize);
  }

  userConfirmTitle(dialog: UserConfirmDialog) {
    return dialog.action === 'lock'
      ? this.t('identity.confirm.lockTitle', 'Lock User')
      : this.t('identity.confirm.resetPasswordTitle', 'Reset Password');
  }

  userConfirmMessage(dialog: UserConfirmDialog) {
    return dialog.action === 'lock'
      ? this.t('identity.confirm.lockUser', 'Lock {name}? This user will not be able to sign in until unlocked.', { name: dialog.user.fullName })
      : this.t('identity.confirm.resetPassword', 'Reset password for {name}? Existing sessions will be revoked.', { name: dialog.user.fullName });
  }

  userConfirmButtonLabel(dialog: UserConfirmDialog) {
    if (this.userConfirmSaving()) {
      return this.t('identity.action.processing', 'Processing...');
    }

    return dialog.action === 'lock'
      ? this.t('identity.action.lock', 'Lock')
      : this.t('identity.action.resetPassword', 'Reset Password');
  }

  roleBadges(roleText?: string | null) {
    return (roleText ?? '').split(',').map(role => role.trim()).filter(Boolean);
  }

  typedValue(prefix: string, value?: string | null) {
    return this.t(`identity.${prefix}.${enumKey(value)}`, readableValue(value));
  }

  verifyLabel(value: boolean) {
    return value ? this.t('identity.value.verified', 'Verified') : this.t('identity.value.pending', 'Pending');
  }

  customerAccountLinkLabel(customer: CustomerAccount) {
    if (customer.customerId) {
      return this.t('identity.customers.linkedCustomer', 'Linked customer');
    }

    if (customer.guestId) {
      return this.t('identity.customers.linkedGuest', 'Linked guest');
    }

    return this.t('identity.customers.standaloneAccount', 'Standalone account');
  }

  setActiveTab(tab: IdentityTab) {
    this.activeTab.set(tab);
    this.error.set('');
    this.toast.set('');
    this.closeUserActionMenu();
    this.closeUserExportMenu();
    this.closeUserConfirmDialog(true);

    if (tab === 'users') this.loadUsers();
    if (tab === 'roles') this.loadRoles();
    if (tab === 'permissions') this.loadPermissions();
    if (tab === 'role-permissions') this.loadRolePermissions();
    if (tab === 'menu-permissions') this.loadRoleMenus();
    if (tab === 'hotel-access' || tab === 'staff-profiles') this.loadHotelAccess();
    if (tab === 'customers') this.loadCustomers();
    if (tab === 'login-activity') this.loadLoginActivity();
    if (tab === 'sessions') this.loadSessions();
    if (tab === 'audit') this.loadAudit();
  }

  setActiveTabGroup(tab: IdentityTabGroupItem) {
    if (this.activeTabGroup() === tab.id) return;
    this.setActiveTab(tab.defaultTab);
  }

  applyUserFilters() {
    this.loadUsers(1);
  }

  setUserTypeFilter(value: string) {
    this.userTypeFilter.set(value);
    this.applyUserFilters();
  }

  setUserStatusFilter(value: string) {
    this.userStatusFilter.set(value);
    this.applyUserFilters();
  }

  resetUserFilters() {
    this.userSearch.set('');
    this.userTypeFilter.set('');
    this.userStatusFilter.set('');
    this.loadUsers(1);
  }

  private applyPreferredRowsPerPage(rowsPerPage: number | null) {
    if (rowsPerPage === null) return;

    const activeTab = this.activeTab();
    const usersChanged = this.userPageSize() !== rowsPerPage;
    const customersChanged = this.customerPageSize() !== rowsPerPage;
    const activityChanged = this.activityPageSize() !== rowsPerPage;
    const sessionsChanged = this.sessionPageSize() !== rowsPerPage;
    const auditChanged = this.auditPageSize() !== rowsPerPage;

    if (usersChanged) {
      this.userPageSize.set(rowsPerPage);
      this.userPageNumber.set(1);
    }

    if (this.rolePageSize() !== rowsPerPage) {
      this.rolePageSize.set(rowsPerPage);
      this.rolePageNumber.set(1);
    }

    if (this.permissionPageSize() !== rowsPerPage) {
      this.permissionPageSize.set(rowsPerPage);
      this.permissionPageNumber.set(1);
    }

    if (this.rolePermissionPageSize() !== rowsPerPage) {
      this.rolePermissionPageSize.set(rowsPerPage);
      this.rolePermissionPageNumber.set(1);
    }

    if (this.menuPageSize() !== rowsPerPage) {
      this.menuPageSize.set(rowsPerPage);
      this.menuPageNumber.set(1);
    }

    if (this.hotelAccessPageSize() !== rowsPerPage) {
      this.hotelAccessPageSize.set(rowsPerPage);
      this.hotelAccessPageNumber.set(1);
    }

    if (this.staffProfilePageSize() !== rowsPerPage) {
      this.staffProfilePageSize.set(rowsPerPage);
      this.staffProfilePageNumber.set(1);
    }

    if (customersChanged) {
      this.customerPageSize.set(rowsPerPage);
      this.customerPageNumber.set(1);
    }

    if (activityChanged) {
      this.activityPageSize.set(rowsPerPage);
      this.activityPageNumber.set(1);
    }

    if (sessionsChanged) {
      this.sessionPageSize.set(rowsPerPage);
      this.sessionPageNumber.set(1);
    }

    if (auditChanged) {
      this.auditPageSize.set(rowsPerPage);
      this.auditPageNumber.set(1);
    }

    if (!this.initialized) return;

    if (usersChanged && activeTab === 'users') this.loadUsers(1);
    if (customersChanged && activeTab === 'customers') this.loadCustomers(1);
    if (activityChanged && activeTab === 'login-activity') this.loadLoginActivity(1);
    if (sessionsChanged && activeTab === 'sessions') this.loadSessions(1);
    if (auditChanged && activeTab === 'audit') this.loadAudit(1);
  }

  changeUserPageSize(value: number | string) {
    const pageSize = Number(value);
    if (!Number.isFinite(pageSize) || pageSize <= 0) return;
    this.userPageSize.set(pageSize);
    this.loadUsers(1);
  }

  goToUserPage(pageNumber: number) {
    const nextPage = Math.max(1, Math.min(pageNumber, this.userTotalPages()));
    if (nextPage === this.userPageNumber() && this.users().length > 0) return;
    this.loadUsers(nextPage);
  }

  changeRolePageSize(value: number | string) {
    this.rolePageSize.set(this.normalizedPageSize(value, this.rolePageSize()));
    this.rolePageNumber.set(1);
  }

  goToRolePage(pageNumber: number) {
    this.rolePageNumber.set(this.clampPage(pageNumber, this.roles().length, this.rolePageSize()));
  }

  changePermissionPageSize(value: number | string) {
    this.permissionPageSize.set(this.normalizedPageSize(value, this.permissionPageSize()));
    this.permissionPageNumber.set(1);
  }

  goToPermissionPage(pageNumber: number) {
    this.permissionPageNumber.set(this.clampPage(pageNumber, this.visiblePermissions().length, this.permissionPageSize()));
  }

  changeRolePermissionPageSize(value: number | string) {
    this.rolePermissionPageSize.set(this.normalizedPageSize(value, this.rolePermissionPageSize()));
    this.rolePermissionPageNumber.set(1);
  }

  goToRolePermissionPage(pageNumber: number) {
    this.rolePermissionPageNumber.set(this.clampPage(pageNumber, this.visibleRolePermissions().length, this.rolePermissionPageSize()));
  }

  changeMenuPageSize(value: number | string) {
    this.menuPageSize.set(this.normalizedPageSize(value, this.menuPageSize()));
    this.menuPageNumber.set(1);
  }

  goToMenuPage(pageNumber: number) {
    this.menuPageNumber.set(this.clampPage(pageNumber, this.filteredMenuRows().length, this.menuPageSize()));
  }

  changeHotelAccessPageSize(value: number | string) {
    this.hotelAccessPageSize.set(this.normalizedPageSize(value, this.hotelAccessPageSize()));
    this.hotelAccessPageNumber.set(1);
  }

  goToHotelAccessPage(pageNumber: number) {
    this.hotelAccessPageNumber.set(this.clampPage(pageNumber, this.hotelAccess().length, this.hotelAccessPageSize()));
  }

  changeStaffProfilePageSize(value: number | string) {
    this.staffProfilePageSize.set(this.normalizedPageSize(value, this.staffProfilePageSize()));
    this.staffProfilePageNumber.set(1);
  }

  goToStaffProfilePage(pageNumber: number) {
    this.staffProfilePageNumber.set(this.clampPage(pageNumber, this.staffProfiles().length, this.staffProfilePageSize()));
  }

  changeCustomerPageSize(value: number | string) {
    this.customerPageSize.set(this.normalizedPageSize(value, this.customerPageSize()));
    this.loadCustomers(1);
  }

  goToCustomerPage(pageNumber: number) {
    const nextPage = this.clampPage(pageNumber, this.customerTotal(), this.customerPageSize());
    if (nextPage === this.customerPageNumber() && this.customerAccounts().length > 0) return;
    this.loadCustomers(nextPage);
  }

  changeActivityPageSize(value: number | string) {
    this.activityPageSize.set(this.normalizedPageSize(value, this.activityPageSize()));
    this.loadLoginActivity(1);
  }

  goToActivityPage(pageNumber: number) {
    const nextPage = this.clampPage(pageNumber, this.loginActivityTotal(), this.activityPageSize());
    if (nextPage === this.activityPageNumber() && this.loginActivity().length > 0) return;
    this.loadLoginActivity(nextPage);
  }

  changeSessionPageSize(value: number | string) {
    this.sessionPageSize.set(this.normalizedPageSize(value, this.sessionPageSize()));
    this.loadSessions(1);
  }

  goToSessionPage(pageNumber: number) {
    const nextPage = this.clampPage(pageNumber, this.sessionTotal(), this.sessionPageSize());
    if (nextPage === this.sessionPageNumber() && this.sessions().length > 0) return;
    this.loadSessions(nextPage);
  }

  changeAuditPageSize(value: number | string) {
    this.auditPageSize.set(this.normalizedPageSize(value, this.auditPageSize()));
    this.loadAudit(1);
  }

  goToAuditPage(pageNumber: number) {
    const nextPage = this.clampPage(pageNumber, this.auditTotal(), this.auditPageSize());
    if (nextPage === this.auditPageNumber() && this.auditLogs().length > 0) return;
    this.loadAudit(nextPage);
  }

  toggleUserExportMenu(event: Event) {
    event.stopPropagation();
    if (this.exporting() || this.userTotal() === 0) return;
    this.userExportMenuOpen.update(open => !open);
  }

  closeUserExportMenu() {
    this.userExportMenuOpen.set(false);
  }

  toggleExportMenu(section: ExportSection, event: Event) {
    event.stopPropagation();
    if (this.exporting() || !this.canExportSection(section)) return;
    this.closeUserExportMenu();
    this.exportMenuOpen.update(current => current === section ? null : section);
  }

  closeExportMenu() {
    this.exportMenuOpen.set(null);
  }

  isExportMenuOpen(section: ExportSection) {
    return this.exportMenuOpen() === section;
  }

  exportSection(section: ExportSection, format: UserExportFormat) {
    this.closeExportMenu();
    if (!this.canExportSection(section)) return;

    const pdfWindow = format === 'Pdf' ? window.open('', '_blank', 'width=1100,height=800') : null;
    if (format === 'Pdf' && !pdfWindow) {
      this.error.set(this.t('identity.error.exportPopupBlocked', 'Unable to open PDF export window. Please allow pop-ups and try again.'));
      return;
    }

    if (section === 'customers') {
      this.exporting.set(true);
      this.identity.listCustomerAccounts({ search: this.customerSearch(), status: this.customerStatus(), pageNumber: 1, pageSize: Math.max(this.customerTotal(), this.customerPageSize()) })
        .pipe(finalize(() => this.exporting.set(false)))
        .subscribe({
          next: res => this.downloadExport(this.customerExportPayload(this.sortCustomerAccounts(res.items, this.customerSort())), format, pdfWindow),
          error: err => {
            pdfWindow?.close();
            this.showError(err, this.t('identity.error.exportCustomers', 'Unable to export customer accounts.'));
          },
        });
      return;
    }

    if (section === 'login-activity') {
      this.exporting.set(true);
      this.identity.listLoginActivity({ search: this.activitySearch(), status: this.activityStatus(), pageNumber: 1, pageSize: Math.max(this.loginActivityTotal(), this.activityPageSize()) })
        .pipe(finalize(() => this.exporting.set(false)))
        .subscribe({
          next: res => this.downloadExport(this.activityExportPayload(this.sortLoginActivity(res.items, this.activitySort())), format, pdfWindow),
          error: err => {
            pdfWindow?.close();
            this.showError(err, this.t('identity.error.exportLoginActivity', 'Unable to export login activity.'));
          },
        });
      return;
    }

    if (section === 'sessions') {
      this.exporting.set(true);
      this.identity.listActiveSessions({ search: this.sessionSearch(), status: this.sessionStatus(), pageNumber: 1, pageSize: Math.max(this.sessionTotal(), this.sessionPageSize()) })
        .pipe(finalize(() => this.exporting.set(false)))
        .subscribe({
          next: res => this.downloadExport(this.sessionsExportPayload(this.sortSessions(res.items, this.sessionSort())), format, pdfWindow),
          error: err => {
            pdfWindow?.close();
            this.showError(err, this.t('identity.error.exportSessions', 'Unable to export sessions.'));
          },
        });
      return;
    }

    if (section === 'audit') {
      this.exporting.set(true);
      this.identity.listAuditLogs({ search: this.auditSearch(), action: this.auditAction(), pageNumber: 1, pageSize: Math.max(this.auditTotal(), this.auditPageSize()) })
        .pipe(finalize(() => this.exporting.set(false)))
        .subscribe({
          next: res => this.downloadExport(this.auditExportPayload(this.sortAuditLogs(res.items, this.auditSort())), format, pdfWindow),
          error: err => {
            pdfWindow?.close();
            this.showError(err, this.t('identity.error.exportAudit', 'Unable to export audit logs.'));
          },
        });
      return;
    }

    this.downloadExport(this.exportPayloadForSection(section), format, pdfWindow);
  }

  exportUsers(format: UserExportFormat) {
    this.closeUserExportMenu();
    if (this.userTotal() === 0) return;

    const pdfWindow = format === 'Pdf' ? window.open('', '_blank', 'width=1100,height=800') : null;
    if (format === 'Pdf' && !pdfWindow) {
      this.error.set(this.t('identity.error.exportPopupBlocked', 'Unable to open PDF export window. Please allow pop-ups and try again.'));
      return;
    }

    const currentRows = this.sortedUsers();
    if (currentRows.length >= this.userTotal()) {
      this.downloadUsers(currentRows, format, pdfWindow);
      return;
    }

    this.exporting.set(true);
    this.identity.listUsers({
      search: this.userSearch(),
      userType: this.userTypeFilter(),
      status: this.userStatusFilter(),
      pageNumber: 1,
      pageSize: Math.max(this.userTotal(), this.userPageSize()),
    })
      .pipe(finalize(() => this.exporting.set(false)))
      .subscribe({
        next: res => this.downloadUsers(this.sortUsers(res.items, this.userSort()), format, pdfWindow),
        error: err => {
          pdfWindow?.close();
          this.showError(err, this.t('identity.error.exportUsers', 'Unable to export users.'));
        },
      });
  }

  loadSummaryCards() {
    const today = this.todayQueryRange();
    forkJoin({
      activeUsers: this.identity.listUsers({ status: 'Active', pageNumber: 1, pageSize: 1 }),
      lockedUsers: this.identity.listUsers({ status: 'Locked', pageNumber: 1, pageSize: 1 }),
      failedLoginsToday: this.identity.listLoginActivity({ status: 'Failed', fromDate: today.fromDate, toDate: today.toDate, pageNumber: 1, pageSize: 1 }),
      activeSessions: this.identity.listActiveSessions({ status: 'Active', pageNumber: 1, pageSize: 1 }),
    }).subscribe({
      next: result => {
        this.activeUsersTotal.set(result.activeUsers.totalCount);
        this.lockedUsersTotal.set(result.lockedUsers.totalCount);
        this.failedLoginsTodayTotal.set(result.failedLoginsToday.totalCount);
        this.activeSessionsTotal.set(result.activeSessions.totalCount);
      },
      error: err => this.showError(err, this.t('identity.error.loadSummaryMetrics', 'Unable to load summary metrics.')),
    });
  }

  loadUsers(pageNumber = this.userPageNumber()) {
    this.closeUserActionMenu();
    this.userPageNumber.set(Math.max(1, pageNumber));
    this.loading.set(true);
    this.identity.listUsers({
      search: this.userSearch(),
      userType: this.userTypeFilter(),
      status: this.userStatusFilter(),
      pageNumber: this.userPageNumber(),
      pageSize: this.userPageSize(),
    })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          const responsePageSize = res.pageSize || this.userPageSize();
          const responsePageNumber = res.pageNumber || this.userPageNumber();
          const responseTotalPages = Math.max(1, Math.ceil(res.totalCount / responsePageSize));

          if (res.totalCount > 0 && res.items.length === 0 && responsePageNumber > responseTotalPages) {
            this.userPageSize.set(responsePageSize);
            this.loadUsers(responseTotalPages);
            return;
          }

          this.users.set(res.items);
          this.userTotal.set(res.totalCount);
          this.userPageSize.set(responsePageSize);
          this.userPageNumber.set(Math.min(responsePageNumber, responseTotalPages));
        },
        error: err => this.showError(err, this.t('identity.error.loadUsers', 'Unable to load users.')),
      });
  }

  loadHotelAccessUserOptions() {
    this.identity.listUsers({
      excludeUserType: 'Customer',
      pageNumber: 1,
      pageSize: 5000,
    }).subscribe({
      next: res => {
        const users = this.usersEligibleForHotelAccess(res.items);
        this.hotelAccessUserOptions.set(users);
        let selectionChanged = false;
        const selectedUserId = this.hotelAccessUserId();
        if (selectedUserId && !users.some(user => user.userId === selectedUserId)) {
          this.hotelAccessUserId.set('');
          this.hotelAccess.set([]);
          selectionChanged = true;
        }

        if (!this.hotelAccessUserId() && users.length > 0) {
          this.hotelAccessUserId.set(users[0].userId);
          selectionChanged = true;
        }

        if (selectionChanged && this.hotelAccessUserId() && (this.activeTab() === 'hotel-access' || this.activeTab() === 'staff-profiles')) {
          this.loadHotelAccess();
        }
      },
      error: err => this.showError(err, this.t('identity.error.loadUsers', 'Unable to load users.')),
    });
  }

  loadRoles() {
    this.identity.listRoles().subscribe({
      next: roles => {
        this.roles.set(roles);
        const firstRole = roles[0]?.roleId ?? null;
        const rolePermissionRoleId = this.normalizeRoleId(this.rolePermissionRoleId()) ?? firstRole;
        const menuPermissionRoleId = this.normalizeRoleId(this.menuPermissionRoleId()) ?? firstRole;

        if (this.rolePermissionRoleId() !== rolePermissionRoleId) {
          this.rolePermissionRoleId.set(rolePermissionRoleId);
        }

        if (this.menuPermissionRoleId() !== menuPermissionRoleId) {
          this.menuPermissionRoleId.set(menuPermissionRoleId);
        }

        if (this.activeTab() === 'role-permissions' && rolePermissionRoleId) {
          this.loadRolePermissions();
        }

        if (this.activeTab() === 'menu-permissions' && menuPermissionRoleId) {
          this.loadRoleMenus();
        }
      },
      error: err => this.showError(err, this.t('identity.error.loadRoles', 'Unable to load roles.')),
    });
  }

  loadPermissions() {
    this.identity.listPermissions().subscribe({
      next: permissions => this.permissions.set(permissions),
      error: err => this.showError(err, this.t('identity.error.loadPermissions', 'Unable to load permissions.')),
    });
  }

  loadMenus() {
    this.identity.listMenus().subscribe({
      next: menus => this.menus.set(menus),
      error: err => this.showError(err, this.t('identity.error.loadMenus', 'Unable to load menus.')),
    });
  }

  openUserEditor(user?: SecurityUser) {
    this.closeUserActionMenu();
    this.editingUserId.set(user?.userId ?? null);
    this.editingCustomerUser.set(user?.userType === 'Customer');
    this.userDraft = user ? {
      fullName: user.fullName,
      userType: user.userType,
      userName: user.userName ?? user.email,
      email: user.email,
      mobileNumber: user.mobileNumber,
      password: null,
      isMfaEnabled: !!user.isMfaEnabled,
      status: user.status,
      roleIds: this.roleIdsForUser(user),
    } : this.emptyUserDraft();
    this.userEditorOpen.set(true);
  }

  closeUserEditor() {
    this.userEditorOpen.set(false);
    this.editingUserId.set(null);
    this.editingCustomerUser.set(false);
    this.userDraft = this.emptyUserDraft();
  }

  isUserRoleSelected(roleId: number) {
    return this.userDraft.roleIds.includes(roleId);
  }

  toggleUserRole(roleId: number, checked: boolean) {
    this.userDraft.roleIds = checked
      ? Array.from(new Set([...this.userDraft.roleIds, roleId]))
      : this.userDraft.roleIds.filter(item => item !== roleId);
  }

  saveUser() {
    if (!this.userDraft.fullName || !this.userDraft.userName || !this.userDraft.email) {
      this.error.set(this.t('identity.validation.userRequired', 'Full name, username, and email are required.'));
      return;
    }

    this.saving.set(true);
    const userId = this.editingUserId();
    const request = { ...this.userDraft, password: this.userDraft.password || null };
    const onSaved = {
      next: () => {
        this.toast.set(this.t('identity.toast.userSaved', 'User saved.'));
        this.closeUserEditor();
        this.reloadUserSurfacesAfterUserChange();
      },
      error: (err: unknown) => this.showError(err, this.t('identity.error.saveUser', 'Unable to save user.')),
    };

    if (userId) {
      this.identity.updateUser(userId, request)
        .pipe(finalize(() => this.saving.set(false)))
        .subscribe(onSaved);
      return;
    }

    this.identity.createUser(request)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe(onSaved);
  }

  toggleUserActionMenu(userId: string, event: Event) {
    event.stopPropagation();
    this.openUserActionMenuId.update(current => current === userId ? null : userId);
  }

  closeUserActionMenu() {
    this.openUserActionMenuId.set(null);
  }

  openUserConfirmDialog(action: UserConfirmAction, user: SecurityUser) {
    this.closeUserActionMenu();
    this.closeUserExportMenu();
    this.userConfirmDialog.set({ action, user });
    this.userConfirmPassword.set('');
    this.userConfirmReason.set('');
    this.userConfirmError.set('');
  }

  closeUserConfirmDialog(force = false) {
    if (this.userConfirmSaving() && !force) return;
    this.userConfirmDialog.set(null);
    this.userConfirmPassword.set('');
    this.userConfirmReason.set('');
    this.userConfirmError.set('');
  }

  confirmUserAction() {
    const dialog = this.userConfirmDialog();
    if (!dialog) return;

    if (dialog.action === 'reset-password') {
      const temporaryPassword = this.userConfirmPassword().trim();
      if (!temporaryPassword) {
        this.userConfirmError.set(this.t('identity.validation.temporaryPasswordRequired', 'Temporary password is required.'));
        return;
      }

      this.userConfirmSaving.set(true);
      this.identity.resetUserPassword(dialog.user.userId, temporaryPassword)
        .pipe(finalize(() => this.userConfirmSaving.set(false)))
        .subscribe({
          next: () => {
            this.toast.set(this.t('identity.toast.passwordReset', 'Temporary password saved and sessions revoked.'));
            this.closeUserConfirmDialog(true);
            this.reloadUserSurfacesAfterUserChange();
          },
          error: err => this.userConfirmError.set(this.errorMessage(err, this.t('identity.error.resetPassword', 'Unable to reset password.'))),
        });
      return;
    }

    const reason = this.userConfirmReason().trim();
    if (!reason) {
      this.userConfirmError.set(this.t('identity.validation.lockReasonRequired', 'Lock reason is required.'));
      return;
    }

    this.userConfirmSaving.set(true);
    this.identity.lockUser(dialog.user.userId, reason)
      .pipe(finalize(() => this.userConfirmSaving.set(false)))
      .subscribe({
        next: () => {
          this.toast.set(this.t('identity.toast.userLocked', 'User locked.'));
          this.closeUserConfirmDialog(true);
          this.reloadUserSurfacesAfterUserChange();
        },
        error: err => this.userConfirmError.set(this.errorMessage(err, this.t('identity.error.lockUser', 'Unable to lock user.'))),
      });
  }

  openHotelAccess(user: SecurityUser) {
    if (!this.canManageStaffHotelScope(user)) return;
    this.closeUserActionMenu();
    this.selectHotelUser(user.userId, true);
  }

  openStaffProfile(user: SecurityUser) {
    if (!this.canManageStaffHotelScope(user)) return;
    this.closeUserActionMenu();
    this.selectStaffProfileUser(user.userId, true);
  }

  openCustomerEditor(customer: CustomerAccount) {
    const user = this.customerSecurityUser(customer);
    if (!user) {
      this.error.set(this.t('identity.customers.noLinkedUser', 'No linked user'));
      return;
    }

    this.openUserEditor(user);
  }

  lockUser(user: SecurityUser) {
    this.openUserConfirmDialog('lock', user);
  }

  unlockUser(user: SecurityUser) {
    this.closeUserActionMenu();
    this.identity.unlockUser(user.userId).subscribe({
      next: () => {
        this.toast.set(this.t('identity.toast.userUnlocked', 'User unlocked.'));
        this.reloadUserSurfacesAfterUserChange();
      },
      error: err => this.showError(err, this.t('identity.error.unlockUser', 'Unable to unlock user.')),
    });
  }

  resetPassword(user: SecurityUser) {
    this.openUserConfirmDialog('reset-password', user);
  }

  editRole(role: SecurityRole) {
    this.editingRoleId.set(role.roleId);
    this.roleDraft = {
      roleCode: role.roleCode,
      roleName: role.roleName,
      description: role.description,
      isSystemRole: role.isSystemRole,
      securityRank: role.securityRank,
      status: role.status,
    };
  }

  resetRoleDraft() {
    this.editingRoleId.set(null);
    this.roleDraft = this.emptyRoleDraft();
  }

  saveRole() {
    if (!this.roleDraft.roleCode || !this.roleDraft.roleName) {
      this.error.set(this.t('identity.validation.roleRequired', 'Role code and role name are required.'));
      return;
    }

    this.saving.set(true);
    const roleId = this.editingRoleId();
    const onSaved = {
      next: () => {
        this.toast.set(this.t('identity.toast.roleSaved', 'Role saved.'));
        this.resetRoleDraft();
        this.loadRoles();
      },
      error: (err: unknown) => this.showError(err, this.t('identity.error.saveRole', 'Unable to save role.')),
    };

    if (roleId) {
      this.identity.updateRole(roleId, this.roleDraft)
        .pipe(finalize(() => this.saving.set(false)))
        .subscribe(onSaved);
      return;
    }

    this.identity.createRole(this.roleDraft)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe(onSaved);
  }

  changeRolePermissionRole(roleId: number | string | null) {
    this.rolePermissionRoleId.set(this.normalizeRoleId(roleId));
    this.loadRolePermissions();
  }

  loadRolePermissions() {
    const roleId = this.normalizeRoleId(this.rolePermissionRoleId()) ?? this.roles()[0]?.roleId;
    if (!roleId) return;
    this.rolePermissionRoleId.set(roleId);
    this.rolePermissionPageNumber.set(1);
    this.loading.set(true);
    this.identity.getRolePermissions(roleId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: permissions => this.rolePermissions.set(permissions),
        error: err => this.showError(err, this.t('identity.error.loadRolePermissions', 'Unable to load role permissions.')),
      });
  }

  toggleRolePermission(permissionId: string, checked: boolean) {
    this.rolePermissions.update(items => items.map(item => item.permissionId === permissionId ? { ...item, canAccess: checked } : item));
  }

  selectedInGroup(group: PermissionGroup) {
    return group.permissions.filter(permission => permission.canAccess).length;
  }

  toggleRolePermissionGroup(group: PermissionGroup, checked: boolean) {
    const permissionIds = new Set(group.permissions.map(permission => permission.permissionId));
    this.rolePermissions.update(items => items.map(item => permissionIds.has(item.permissionId) ? { ...item, canAccess: checked } : item));
  }

  setAllRolePermissions(checked: boolean) {
    this.rolePermissions.update(items => items.map(item => ({ ...item, canAccess: checked })));
  }

  copyRolePermissions() {
    const roleId = this.copyPermissionRoleId();
    if (!roleId) return;
    this.identity.getRolePermissions(roleId).subscribe({
      next: permissions => this.rolePermissions.set(permissions),
      error: err => this.showError(err, this.t('identity.error.copyPermissions', 'Unable to copy permissions.')),
    });
  }

  saveRolePermissions() {
    const roleId = this.rolePermissionRoleId();
    if (!roleId) return;
    this.saving.set(true);
    this.identity.setRolePermissions(roleId, {
      permissions: this.rolePermissions().map(permission => ({
        permissionId: permission.permissionId,
        canAccess: permission.canAccess,
      })),
    })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toast.set(this.t('identity.toast.rolePermissionsSaved', 'Role permissions saved.'));
          this.loadRoles();
        },
        error: err => this.showError(err, this.t('identity.error.savePermissions', 'Unable to save permissions.')),
      });
  }

  changeMenuPermissionRole(roleId: number | string | null) {
    this.menuPermissionRoleId.set(this.normalizeRoleId(roleId));
    this.loadRoleMenus();
  }

  loadRoleMenus() {
    const roleId = this.normalizeRoleId(this.menuPermissionRoleId()) ?? this.roles()[0]?.roleId;
    if (!roleId) return;
    this.menuPermissionRoleId.set(roleId);
    this.menuPageNumber.set(1);
    this.loading.set(true);
    this.identity.getRoleMenus(roleId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: menus => this.roleMenus.set(menus),
        error: err => this.showError(err, this.t('identity.error.loadMenuPermissions', 'Unable to load menu permissions.')),
      });
  }

  menuFlagValue(menu: MenuPermission, flag: MenuPermissionFlag) {
    return menu[flag];
  }

  menuFlagLabel(flag: MenuPermissionFlag) {
    return ({
      canView: this.t('identity.menuFlag.view', 'View'),
      canAdd: this.t('identity.menuFlag.add', 'Add'),
      canEdit: this.t('identity.menuFlag.edit', 'Edit'),
      canDelete: this.t('identity.menuFlag.delete', 'Delete'),
      canApprove: this.t('identity.menuFlag.approve', 'Approve'),
      canExport: this.t('identity.menuFlag.export', 'Export'),
    } satisfies Record<MenuPermissionFlag, string>)[flag];
  }

  menuFlagShortLabel(flag: MenuPermissionFlag) {
    return this.menuFlagLabel(flag).slice(0, 1);
  }

  menuName(menu: MenuPermission) {
    const codeKey = `nav.${dashKey(menu.menuCode)}`;
    const codeValue = this.translations.translate(codeKey);
    if (codeValue !== codeKey) {
      return codeValue;
    }

    const nameKey = `nav.${dashKey(menu.menuName)}`;
    return this.translations.translateOrDefault(nameKey, menu.menuName);
  }

  selectedMenuFlagCount(menu: MenuPermission) {
    return this.menuFlags.filter(flag => menu[flag]).length;
  }

  toggleMenuFlag(menuId: string, flag: MenuPermissionFlag, checked: boolean) {
    this.roleMenus.update(menus => this.mapMenus(menus, menu => menu.menuId === menuId ? { ...menu, [flag]: checked } : menu));
  }

  toggleMenuRow(menuId: string, checked: boolean) {
    this.roleMenus.update(menus => this.mapMenus(menus, menu => menu.menuId === menuId
      ? this.menuFlags.reduce((next, flag) => ({ ...next, [flag]: checked }), { ...menu })
      : menu));
  }

  setAllMenuFlags(checked: boolean) {
    this.roleMenus.update(menus => this.mapMenus(menus, menu =>
      this.menuFlags.reduce((next, flag) => ({ ...next, [flag]: checked }), { ...menu })));
  }

  saveRoleMenus() {
    const roleId = this.menuPermissionRoleId();
    if (!roleId) return;
    this.saving.set(true);
    this.identity.setRoleMenus(roleId, {
      menus: this.flattenMenus(this.roleMenus()).map(row => ({
        menuId: row.node.menuId,
        canView: row.node.canView,
        canAdd: row.node.canAdd,
        canEdit: row.node.canEdit,
        canDelete: row.node.canDelete,
        canApprove: row.node.canApprove,
        canExport: row.node.canExport,
      })),
    })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => this.toast.set(this.t('identity.toast.menuPermissionsSaved', 'Menu permissions saved.')),
        error: err => this.showError(err, this.t('identity.error.saveMenuPermissions', 'Unable to save menu permissions.')),
      });
  }

  selectHotelUser(userId: string, switchTab: boolean) {
    this.hotelAccessUserId.set(userId);
    this.hotelAccessPageNumber.set(1);
    if (switchTab) this.activeTab.set('hotel-access');
    this.loadHotelAccess();
  }

  selectStaffProfileUser(userId: string, switchTab: boolean) {
    this.hotelAccessUserId.set(userId);
    this.staffProfilePageNumber.set(1);
    if (switchTab) this.activeTab.set('staff-profiles');
    this.loadHotelAccess();
  }

  loadHotelAccess() {
    const userId = this.hotelAccessUserId();
    if (!userId) return;
    this.loading.set(true);
    this.identity.getHotelAccess(userId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: access => this.hotelAccess.set(access),
        error: err => this.showError(err, this.t('identity.error.loadHotelAccess', 'Unable to load hotel access.')),
      });
  }

  toggleHotelAccess(hotelId: string, checked: boolean) {
    this.hotelAccess.update(items => {
      const hasPrimaryAfterChange = items.some(item =>
        item.hotelId === hotelId
          ? checked && item.isPrimaryHotel
          : item.canAccessHotel && item.isPrimaryHotel);

      return items.map(item => item.hotelId === hotelId
        ? {
            ...item,
            canAccessHotel: checked,
            isPrimaryHotel: checked ? item.isPrimaryHotel || !hasPrimaryAfterChange : false,
          }
        : item);
    });
  }

  setPrimaryHotel(hotelId: string) {
    this.hotelAccess.update(items => items.map(item => ({
      ...item,
      canAccessHotel: item.hotelId === hotelId ? true : item.canAccessHotel,
      isPrimaryHotel: item.hotelId === hotelId,
    })));
  }

  updateStaffProfileField(hotelId: string, field: 'employeeId' | 'designation', value: string) {
    this.hotelAccess.update(items => items.map(item => item.hotelId === hotelId ? { ...item, [field]: value } : item));
  }

  saveHotelAccess() {
    const userId = this.hotelAccessUserId();
    if (!userId) return;
    this.saving.set(true);
    this.identity.setHotelAccess(userId, {
      hotels: this.hotelAccess().map(hotel => ({
        hotelId: hotel.hotelId,
        employeeId: hotel.employeeId,
        departmentId: hotel.departmentId,
        designation: hotel.designation,
        canAccessHotel: hotel.canAccessHotel,
        isPrimaryHotel: hotel.isPrimaryHotel,
      })),
    })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => this.toast.set(this.t('identity.toast.hotelAccessSaved', 'Hotel access saved.')),
        error: err => this.showError(err, this.t('identity.error.saveHotelAccess', 'Unable to save hotel access.')),
      });
  }

  saveStaffProfiles() {
    const userId = this.hotelAccessUserId();
    if (!userId) return;
    this.saving.set(true);
    this.identity.setHotelAccess(userId, {
      hotels: this.hotelAccess().map(hotel => ({
        hotelId: hotel.hotelId,
        employeeId: hotel.employeeId,
        departmentId: hotel.departmentId,
        designation: hotel.designation,
        canAccessHotel: hotel.canAccessHotel,
        isPrimaryHotel: hotel.isPrimaryHotel,
      })),
    })
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => this.toast.set(this.t('identity.toast.staffProfilesSaved', 'Staff profiles saved.')),
        error: err => this.showError(err, this.t('identity.error.saveStaffProfiles', 'Unable to save staff profiles.')),
      });
  }

  loadCustomers(pageNumber = this.customerPageNumber()) {
    this.closeUserActionMenu();
    this.customerPageNumber.set(Math.max(1, pageNumber));
    this.loading.set(true);
    this.identity.listCustomerAccounts({ search: this.customerSearch(), status: this.customerStatus(), pageNumber: this.customerPageNumber(), pageSize: this.customerPageSize() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.customerAccounts.set(res.items);
          this.customerTotal.set(res.totalCount);
          this.customerPageNumber.set(Math.min(res.pageNumber || this.customerPageNumber(), this.pageTotal(res.totalCount, res.pageSize || this.customerPageSize())));
          this.customerPageSize.set(res.pageSize || this.customerPageSize());
        },
        error: err => this.showError(err, this.t('identity.error.loadCustomers', 'Unable to load customer accounts.')),
      });
  }

  resetCustomerFilters() {
    this.customerSearch.set('');
    this.customerStatus.set('');
    this.loadCustomers(1);
  }

  loadLoginActivity(pageNumber = this.activityPageNumber()) {
    this.activityPageNumber.set(Math.max(1, pageNumber));
    this.loading.set(true);
    this.identity.listLoginActivity({ search: this.activitySearch(), status: this.activityStatus(), pageNumber: this.activityPageNumber(), pageSize: this.activityPageSize() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.loginActivity.set(res.items);
          this.loginActivityTotal.set(res.totalCount);
          this.activityPageNumber.set(Math.min(res.pageNumber || this.activityPageNumber(), this.pageTotal(res.totalCount, res.pageSize || this.activityPageSize())));
          this.activityPageSize.set(res.pageSize || this.activityPageSize());
        },
        error: err => this.showError(err, this.t('identity.error.loadLoginActivity', 'Unable to load login activity.')),
      });
  }

  resetActivityFilters() {
    this.activitySearch.set('');
    this.activityStatus.set('');
    this.loadLoginActivity(1);
  }

  loadSessions(pageNumber = this.sessionPageNumber()) {
    this.sessionPageNumber.set(Math.max(1, pageNumber));
    this.loading.set(true);
    this.identity.listActiveSessions({ search: this.sessionSearch(), status: this.sessionStatus(), pageNumber: this.sessionPageNumber(), pageSize: this.sessionPageSize() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.sessions.set(res.items);
          this.sessionTotal.set(res.totalCount);
          this.sessionPageNumber.set(Math.min(res.pageNumber || this.sessionPageNumber(), this.pageTotal(res.totalCount, res.pageSize || this.sessionPageSize())));
          this.sessionPageSize.set(res.pageSize || this.sessionPageSize());
        },
        error: err => this.showError(err, this.t('identity.error.loadSessions', 'Unable to load sessions.')),
      });
  }

  resetSessionFilters() {
    this.sessionSearch.set('');
    this.sessionStatus.set('');
    this.loadSessions(1);
  }

  revokeSession(session: UserSession) {
    const reason = window.prompt(this.t('identity.prompt.revokeReason', 'Revoke reason')) ?? this.t('identity.prompt.revokedFromUserSecurity', 'Revoked from User & Security');
    if (!reason) return;
    this.identity.revokeSession(session.sessionId, reason).subscribe({
      next: () => {
        this.toast.set(this.t('identity.toast.sessionRevoked', 'Session revoked.'));
        this.loadSummaryCards();
        this.loadSessions();
      },
      error: err => this.showError(err, this.t('identity.error.revokeSession', 'Unable to revoke session.')),
    });
  }

  loadAudit(pageNumber = this.auditPageNumber()) {
    this.auditPageNumber.set(Math.max(1, pageNumber));
    this.loading.set(true);
    this.identity.listAuditLogs({ search: this.auditSearch(), action: this.auditAction(), pageNumber: this.auditPageNumber(), pageSize: this.auditPageSize() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.auditLogs.set(res.items);
          this.auditTotal.set(res.totalCount);
          this.auditPageNumber.set(Math.min(res.pageNumber || this.auditPageNumber(), this.pageTotal(res.totalCount, res.pageSize || this.auditPageSize())));
          this.auditPageSize.set(res.pageSize || this.auditPageSize());
        },
        error: err => this.showError(err, this.t('identity.error.loadAuditLogs', 'Unable to load audit logs.')),
      });
  }

  resetAuditFilters() {
    this.auditSearch.set('');
    this.auditAction.set('');
    this.loadAudit(1);
  }

  yesNo(value: boolean) {
    return value ? this.t('common.yes', 'Yes') : this.t('common.no', 'No');
  }

  formatDate(value?: string | null) {
    if (!value) return '-';
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return '-';
    return date.toLocaleString(this.translations.activeLanguage());
  }

  auditDetail(audit: AuditLog) {
    if (audit.beforeValue && audit.afterValue) {
      return this.t('identity.audit.changedFromTo', '{before} -> {after}', {
        before: audit.beforeValue,
        after: audit.afterValue,
      });
    }

    return audit.afterValue || audit.beforeValue || '-';
  }

  private todayQueryRange() {
    const now = new Date();
    const start = new Date(now.getFullYear(), now.getMonth(), now.getDate());
    const end = new Date(start);
    end.setDate(start.getDate() + 1);
    return {
      fromDate: start.toISOString(),
      toDate: end.toISOString(),
    };
  }

  private emptyUserDraft(): SecurityUserSaveRequest {
    return {
      fullName: '',
      userType: 'Staff',
      userName: '',
      email: '',
      mobileNumber: '',
      password: '',
      isMfaEnabled: false,
      status: 'Active',
      roleIds: [],
    };
  }

  private emptyRoleDraft(): SecurityRoleSaveRequest {
    return {
      roleCode: '',
      roleName: '',
      description: '',
      isSystemRole: false,
      securityRank: 0,
      status: 'Active',
    };
  }

  private roleIdsFromText(roleText?: string | null) {
    if (!roleText) return [];
    const values = roleText.split(',').map(item => item.trim().toLowerCase()).filter(Boolean);
    return this.roles()
      .filter(role => values.includes(role.roleName.toLowerCase()) || values.includes(role.roleCode.toLowerCase()))
      .map(role => role.roleId);
  }

  private roleIdsForUser(user: SecurityUser) {
    const roleIds = this.roleIdsFromText(user.roles);
    if (roleIds.length > 0 || user.userType !== 'Customer') {
      return roleIds;
    }

    return this.roles()
      .filter(role => role.roleCode.toLowerCase() === 'customer' || role.roleName.toLowerCase() === 'customer')
      .map(role => role.roleId);
  }

  canManageStaffHotelScope(user: SecurityUser) {
    return (user.userType || '').toLowerCase() !== 'customer';
  }

  private usersEligibleForHotelAccess(users: SecurityUser[]) {
    return users.filter(user => this.canManageStaffHotelScope(user));
  }

  private reloadUserSurfacesAfterUserChange() {
    this.loadSummaryCards();
    this.loadHotelAccessUserOptions();
    if (this.activeTab() === 'customers') {
      this.loadCustomers();
      return;
    }

    this.loadUsers();
  }

  private groupPermissions(permissions: Permission[]): PermissionGroup[] {
    const groups = new Map<string, Permission[]>();
    const order = new Map<string, number>();

    for (const permission of permissions) {
      const key = permission.moduleName || 'General';
      if (!order.has(key)) order.set(key, order.size);
      groups.set(key, [...(groups.get(key) ?? []), permission]);
    }

    return Array.from(groups.entries()).map(([moduleName, items]) => ({
      moduleName,
      permissions: items,
    })).sort((a, b) => (order.get(a.moduleName) ?? 0) - (order.get(b.moduleName) ?? 0));
  }

  private sortUsers(users: SecurityUser[], sort: UserSort) {
    return [...users].sort((left, right) => {
      if (sort.column === 'lastLogin') {
        return this.compareDates(left.lastLoginOnUtc, right.lastLoginOnUtc, sort.direction);
      }

      return this.compareUsers(left, right, sort.column) * (sort.direction === 'asc' ? 1 : -1);
    });
  }

  private compareUsers(left: SecurityUser, right: SecurityUser, column: Exclude<UserSortColumn, 'lastLogin'>) {
    const leftValue = column === 'fullName' ? left.fullName : column === 'userType' ? this.userTypeLabel(left.userType) : this.statusLabel(left.status);
    const rightValue = column === 'fullName' ? right.fullName : column === 'userType' ? this.userTypeLabel(right.userType) : this.statusLabel(right.status);
    return leftValue.localeCompare(rightValue, undefined, { sensitivity: 'base', numeric: true });
  }

  private compareDates(left: string | null | undefined, right: string | null | undefined, direction: SortDirection) {
    const leftTime = this.dateSortValue(left);
    const rightTime = this.dateSortValue(right);

    if (leftTime === null && rightTime === null) return 0;
    if (leftTime === null) return 1;
    if (rightTime === null) return -1;

    const result = leftTime - rightTime;
    return direction === 'asc' ? result : -result;
  }

  private dateSortValue(value?: string | null) {
    if (!value) return null;
    const time = new Date(value).getTime();
    return Number.isNaN(time) ? null : time;
  }

  private nextSort<TColumn extends string>(sort: TableSort<TColumn>, column: TColumn): TableSort<TColumn> {
    return {
      column,
      direction: sort.column === column && sort.direction === 'asc' ? 'desc' : 'asc',
    };
  }

  private pageItems<T>(items: T[], pageNumber: number, pageSize: number) {
    const start = (Math.max(1, pageNumber) - 1) * pageSize;
    return items.slice(start, start + pageSize);
  }

  private normalizedPageSize(value: number | string, fallback: number) {
    const pageSize = Number(value);
    return Number.isFinite(pageSize) && pageSize > 0 ? pageSize : fallback;
  }

  private clampPage(pageNumber: number, total: number, pageSize: number) {
    return Math.max(1, Math.min(pageNumber, this.pageTotal(total, pageSize)));
  }

  private sortBy<T, TColumn extends string>(items: T[], sort: TableSort<TColumn>, accessors: Record<TColumn, (item: T) => string | number | boolean | null | undefined>) {
    return [...items].sort((left, right) => this.compareSortValues(accessors[sort.column](left), accessors[sort.column](right), sort.direction));
  }

  private compareSortValues(left: string | number | boolean | null | undefined, right: string | number | boolean | null | undefined, direction: SortDirection) {
    const leftValue = left ?? '';
    const rightValue = right ?? '';
    let result = 0;

    if (typeof leftValue === 'number' || typeof rightValue === 'number' || typeof leftValue === 'boolean' || typeof rightValue === 'boolean') {
      result = Number(leftValue) - Number(rightValue);
    } else {
      result = String(leftValue).localeCompare(String(rightValue), undefined, { sensitivity: 'base', numeric: true });
    }

    return direction === 'asc' ? result : -result;
  }

  private sortRoles(roles: SecurityRole[], sort: TableSort<RoleSortColumn>) {
    return this.sortBy(roles, sort, {
      roleCode: role => role.roleCode,
      roleName: role => role.roleName,
      status: role => this.statusLabel(role.status),
      userCount: role => role.userCount,
      permissionCount: role => role.permissionCount,
    });
  }

  private sortPermissions(permissions: Permission[], sort: TableSort<PermissionSortColumn>) {
    return this.sortBy(permissions, sort, {
      moduleName: permission => permission.moduleName,
      permissionCode: permission => permission.permissionCode,
      permissionName: permission => permission.permissionName,
      status: permission => this.statusLabel(permission.status),
      canAccess: permission => !!permission.canAccess,
    });
  }

  private sortMenuRows(rows: MenuRow[], sort: TableSort<MenuSortColumn>) {
    return this.sortBy(rows, sort, {
      menu: row => this.menuName(row.node),
      route: row => row.node.routePath || '',
      granted: row => this.selectedMenuFlagCount(row.node),
    });
  }

  private sortHotelAccess(hotels: HotelAccess[], sort: TableSort<HotelSortColumn>) {
    return this.sortBy(hotels, sort, {
      hotelName: hotel => hotel.hotelName,
      access: hotel => hotel.canAccessHotel,
      primary: hotel => hotel.isPrimaryHotel,
      status: hotel => this.statusLabel(hotel.status),
    });
  }

  private sortStaffProfiles(hotels: HotelAccess[], sort: TableSort<StaffProfileSortColumn>) {
    return this.sortBy(hotels, sort, {
      hotelName: hotel => hotel.hotelName,
      employeeId: hotel => hotel.employeeId || '',
      department: hotel => hotel.departmentName || '',
      designation: hotel => hotel.designation || '',
      status: hotel => this.statusLabel(hotel.status),
    });
  }

  private sortCustomerAccounts(customers: CustomerAccount[], sort: TableSort<CustomerSortColumn>) {
    if (sort.column === 'lastLogin') return [...customers].sort((a, b) => this.compareDates(a.lastLoginOnUtc, b.lastLoginOnUtc, sort.direction));
    if (sort.column === 'created') return [...customers].sort((a, b) => this.compareDates(a.createdOnUtc, b.createdOnUtc, sort.direction));
    return this.sortBy(customers, sort, {
      account: customer => this.customerDisplayName(customer),
      username: customer => customer.userName || '',
      mobile: customer => customer.mobileNumber || '',
      emailVerified: customer => customer.isEmailVerified,
      mobileVerified: customer => customer.isMobileVerified,
      status: customer => this.statusLabel(this.customerEffectiveStatus(customer)),
      lastLogin: customer => customer.lastLoginOnUtc || '',
      created: customer => customer.createdOnUtc,
    });
  }

  private sortLoginActivity(items: LoginActivity[], sort: TableSort<ActivitySortColumn>) {
    if (sort.column === 'when') return [...items].sort((a, b) => this.compareDates(a.createdOnUtc, b.createdOnUtc, sort.direction));
    return this.sortBy(items, sort, {
      when: item => item.createdOnUtc,
      user: item => item.fullName || item.customerAccountId || '',
      type: item => this.typedValue('loginType', item.loginType),
      identifier: item => item.loginIdentifier || '',
      status: item => this.statusLabel(item.loginStatus),
      ip: item => item.ipAddress || '',
      device: item => item.deviceId || '',
    });
  }

  private sortSessions(sessions: UserSession[], sort: TableSort<SessionSortColumn>) {
    if (sort.column === 'started') return [...sessions].sort((a, b) => this.compareDates(a.startedOnUtc, b.startedOnUtc, sort.direction));
    if (sort.column === 'lastActivity') return [...sessions].sort((a, b) => this.compareDates(a.lastActivityOnUtc, b.lastActivityOnUtc, sort.direction));
    if (sort.column === 'expires') return [...sessions].sort((a, b) => this.compareDates(a.expiresOnUtc, b.expiresOnUtc, sort.direction));
    return this.sortBy(sessions, sort, {
      user: session => session.fullName || session.customerAccountId || '',
      type: session => this.typedValue('sessionType', session.sessionType),
      status: session => this.statusLabel(session.status),
      started: session => session.startedOnUtc,
      lastActivity: session => session.lastActivityOnUtc || '',
      expires: session => session.expiresOnUtc || '',
      ip: session => session.ipAddress || '',
    });
  }

  private sortAuditLogs(logs: AuditLog[], sort: TableSort<AuditSortColumn>) {
    if (sort.column === 'when') return [...logs].sort((a, b) => this.compareDates(a.createdOnUtc, b.createdOnUtc, sort.direction));
    return this.sortBy(logs, sort, {
      when: audit => audit.createdOnUtc,
      actor: audit => audit.actorName || audit.actorUserId || '',
      action: audit => audit.action,
      entity: audit => audit.entityName,
      hotel: audit => audit.hotelName || '',
      ip: audit => audit.ipAddress || '',
    });
  }

  private downloadUsers(users: SecurityUser[], format: UserExportFormat, pdfWindow: Window | null = null) {
    if (users.length === 0) return;

    if (format === 'Excel') {
      this.downloadUsersExcel(users);
      return;
    }

    if (format === 'Pdf') {
      this.openUsersPdf(users, pdfWindow);
      return;
    }

    this.downloadUsersCsv(users);
  }

  private userExportHeaders() {
    return [
      this.t('identity.column.fullName', 'Full Name'),
      this.t('identity.column.username', 'Username'),
      this.t('identity.column.email', 'Email'),
      this.t('identity.column.mobile', 'Mobile'),
      this.t('identity.column.userType', 'User Type'),
      this.t('identity.column.roles', 'Roles'),
      this.t('identity.column.primaryHotel', 'Primary Hotel'),
      this.t('identity.column.department', 'Department'),
      this.t('common.status', 'Status'),
      this.t('identity.column.lastLogin', 'Last Login'),
      this.t('identity.column.lastActivity', 'Last Activity'),
      this.t('identity.column.passwordChanged', 'Password Changed'),
      this.t('identity.column.created', 'Created'),
      this.t('identity.column.mfa', 'MFA'),
      this.t('identity.column.failedAttempts', 'Failed Attempts'),
      this.t('identity.column.lockedUntil', 'Locked Until'),
    ];
  }

  private userExportRows(users: SecurityUser[]) {
    return users.map(user => [
      user.fullName,
      user.userName || '',
      user.email || '',
      user.mobileNumber || '',
      this.userTypeLabel(user.userType),
      this.roleBadges(user.roles).join('; '),
      user.primaryHotel || '',
      user.department || '',
      this.statusLabel(user.status),
      this.formatDate(user.lastLoginOnUtc),
      this.formatDate(user.lastActivityOnUtc),
      this.formatDate(user.passwordChangedOnUtc),
      this.formatDate(user.createdOnUtc),
      this.yesNo(!!user.isMfaEnabled),
      user.accessFailedCount ?? 0,
      this.formatDate(user.lockoutEndUtc),
    ]);
  }

  private downloadUsersCsv(users: SecurityUser[]) {
    const headers = [
      ...this.userExportHeaders(),
    ];
    const rows = this.userExportRows(users);

    const csv = [headers, ...rows]
      .map(row => row.map(value => this.csvCell(value)).join(','))
      .join('\r\n');
    this.downloadBlob(['\ufeff', csv], 'text/csv;charset=utf-8;', this.exportFileName('csv'));
    this.toast.set(this.t('identity.toast.usersExportedFormat', 'Users exported to {format}.', { format: 'CSV' }));
  }

  private downloadUsersExcel(users: SecurityUser[]) {
    const html = this.userExportTableHtml(users);
    this.downloadBlob(['\ufeff', html], 'application/vnd.ms-excel;charset=utf-8;', this.exportFileName('xls'));
    this.toast.set(this.t('identity.toast.usersExportedFormat', 'Users exported to {format}.', { format: 'Excel' }));
  }

  private openUsersPdf(users: SecurityUser[], pdfWindow: Window | null) {
    const printWindow = pdfWindow ?? window.open('', '_blank', 'width=1100,height=800');
    if (!printWindow) {
      this.error.set(this.t('identity.error.exportPopupBlocked', 'Unable to open PDF export window. Please allow pop-ups and try again.'));
      return;
    }

    const title = this.t('identity.users.exportTitle', 'Users & Security Export');
    const generated = new Date().toLocaleString(this.translations.activeLanguage());
    printWindow.document.open();
    printWindow.document.write(`<!doctype html>
      <html>
        <head>
          <meta charset="utf-8">
          <title>${this.htmlCell(title)}</title>
          <style>
            @page { size: landscape; margin: 14mm; }
            body { color: #172033; font-family: Arial, sans-serif; }
            h1 { margin: 0 0 4px; font-size: 20px; }
            p { margin: 0 0 14px; color: #56657a; font-size: 11px; }
            table { width: 100%; border-collapse: collapse; font-size: 9px; }
            th, td { padding: 5px 6px; border: 1px solid #cbd5e1; text-align: left; vertical-align: top; }
            th { background: #173f63; color: #fff; }
            tr:nth-child(even) td { background: #f6f9fc; }
          </style>
        </head>
        <body>
          <h1>${this.htmlCell(title)}</h1>
          <p>${this.htmlCell(this.t('identity.users.generatedOn', 'Generated on {date}', { date: generated }))}</p>
          ${this.userExportTableHtml(users)}
        </body>
      </html>`);
    printWindow.document.close();
    setTimeout(() => {
      printWindow.focus();
      printWindow.print();
    }, 250);
    this.toast.set(this.t('identity.toast.usersPdfOpened', 'PDF export opened.'));
  }

  private userExportTableHtml(users: SecurityUser[]) {
    const headers = this.userExportHeaders();
    const rows = this.userExportRows(users);
    const head = headers.map(header => `<th>${this.htmlCell(header)}</th>`).join('');
    const body = rows.map(row => `<tr>${row.map(value => `<td>${this.htmlCell(value)}</td>`).join('')}</tr>`).join('');
    return `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table>`;
  }

  canExportSection(section: ExportSection) {
    if (section === 'customers') return this.customerTotal() > 0;
    if (section === 'login-activity') return this.loginActivityTotal() > 0;
    if (section === 'sessions') return this.sessionTotal() > 0;
    if (section === 'audit') return this.auditTotal() > 0;
    return this.exportPayloadForSection(section).rows.length > 0;
  }

  private exportPayloadForSection(section: ExportSection): ExportPayload {
    switch (section) {
      case 'roles':
        return this.rolesExportPayload(this.sortedRoles());
      case 'permissions':
        return this.permissionsExportPayload(this.sortedPermissions(), this.t('identity.permissions.exportTitle', 'Permissions Export'), 'permissions');
      case 'role-permissions':
        return this.permissionsExportPayload(this.sortedRolePermissions(), this.t('identity.rolePermissions.exportTitle', 'Role Permissions Export'), 'role-permissions', true);
      case 'menu-permissions':
        return this.menuExportPayload(this.sortedMenuRows());
      case 'hotel-access':
        return this.hotelAccessExportPayload(this.sortedHotelAccess());
      case 'staff-profiles':
        return this.staffProfilesExportPayload(this.sortedStaffProfiles());
      default:
        return { title: '', fileBaseName: 'identity-export', headers: [], rows: [] };
    }
  }

  private rolesExportPayload(roles: SecurityRole[]): ExportPayload {
    return {
      title: this.t('identity.roles.exportTitle', 'Roles Export'),
      fileBaseName: 'identity-roles',
      headers: [
        this.t('identity.column.roleCode', 'Role Code'),
        this.t('identity.column.roleName', 'Role Name'),
        this.t('common.description', 'Description'),
        this.t('identity.column.systemRole', 'System Role'),
        this.t('common.status', 'Status'),
        this.t('identity.metric.users', 'Users'),
        this.t('identity.metric.permissions', 'Permissions'),
      ],
      rows: roles.map(role => [
        role.roleCode,
        role.roleName,
        role.description || '',
        this.yesNo(role.isSystemRole),
        this.statusLabel(role.status),
        role.userCount,
        role.permissionCount,
      ]),
    };
  }

  private permissionsExportPayload(permissions: Permission[], title: string, fileBaseName: string, includeAccess = false): ExportPayload {
    const headers = [
      this.t('identity.column.module', 'Module'),
      this.t('identity.column.permissionCode', 'Permission Code'),
      this.t('identity.column.permissionName', 'Permission Name'),
      this.t('common.description', 'Description'),
      this.t('common.status', 'Status'),
    ];
    if (includeAccess) headers.push(this.t('identity.column.access', 'Access'));

    return {
      title,
      fileBaseName: `identity-${fileBaseName}`,
      headers,
      rows: permissions.map(permission => {
        const row: ExportCell[] = [
          permission.moduleName,
          permission.permissionCode,
          permission.permissionName,
          permission.description || '',
          this.statusLabel(permission.status),
        ];
        if (includeAccess) row.push(permission.canAccess ? this.t('identity.value.granted', 'Granted') : this.t('identity.value.blocked', 'Blocked'));
        return row;
      }),
    };
  }

  private menuExportPayload(rows: MenuRow[]): ExportPayload {
    return {
      title: this.t('identity.menuPermissions.exportTitle', 'Menu Permissions Export'),
      fileBaseName: 'identity-menu-permissions',
      headers: [
        this.t('identity.column.menu', 'Menu'),
        this.t('identity.column.menuCode', 'Menu Code'),
        this.t('identity.column.route', 'Route'),
        this.t('identity.column.granted', 'Granted'),
        ...this.menuFlags.map(flag => this.menuFlagLabel(flag)),
      ],
      rows: rows.map(row => [
        this.menuName(row.node),
        row.node.menuCode,
        row.node.routePath || '',
        this.t('identity.count.ofTotal', '{count} of {total}', { count: this.selectedMenuFlagCount(row.node), total: this.menuFlags.length }),
        ...this.menuFlags.map(flag => this.yesNo(this.menuFlagValue(row.node, flag))),
      ]),
    };
  }

  private hotelAccessExportPayload(hotels: HotelAccess[]): ExportPayload {
    return {
      title: this.t('identity.hotelAccess.exportTitle', 'Hotel Access Export'),
      fileBaseName: 'identity-hotel-access',
      headers: [
        this.t('identity.column.hotel', 'Hotel'),
        this.t('identity.column.access', 'Access'),
        this.t('identity.column.primary', 'Primary'),
        this.t('common.status', 'Status'),
      ],
      rows: hotels.map(hotel => [
        hotel.hotelName,
        hotel.canAccessHotel ? this.t('identity.value.granted', 'Granted') : this.t('identity.value.blocked', 'Blocked'),
        this.yesNo(hotel.isPrimaryHotel),
        this.statusLabel(hotel.status),
      ]),
    };
  }

  private staffProfilesExportPayload(hotels: HotelAccess[]): ExportPayload {
    return {
      title: this.t('identity.staffProfiles.exportTitle', 'Staff Profiles Export'),
      fileBaseName: 'identity-staff-profiles',
      headers: [
        this.t('identity.column.hotel', 'Hotel'),
        this.t('identity.column.employeeId', 'Employee Id'),
        this.t('identity.column.department', 'Department'),
        this.t('identity.column.designation', 'Designation'),
        this.t('common.status', 'Status'),
      ],
      rows: hotels.map(hotel => [
        hotel.hotelName,
        hotel.employeeId || '',
        hotel.departmentName || '',
        hotel.designation || '',
        this.statusLabel(hotel.status),
      ]),
    };
  }

  private customerExportPayload(customers: CustomerAccount[]): ExportPayload {
    return {
      title: this.t('identity.customers.exportTitle', 'Customer Accounts Export'),
      fileBaseName: 'identity-customer-accounts',
      headers: [
        this.t('identity.column.account', 'Account'),
        this.t('identity.column.username', 'Username'),
        this.t('identity.column.mobile', 'Mobile'),
        this.t('identity.column.emailVerified', 'Email Verified'),
        this.t('identity.column.mobileVerified', 'Mobile Verified'),
        this.t('common.status', 'Status'),
        this.t('identity.column.lastLogin', 'Last Login'),
        this.t('identity.column.created', 'Created'),
      ],
      rows: customers.map(customer => [
        this.customerDisplayName(customer),
        customer.userName || '',
        customer.mobileNumber || '',
        this.verifyLabel(customer.isEmailVerified),
        this.verifyLabel(customer.isMobileVerified),
        this.statusLabel(this.customerEffectiveStatus(customer)),
        this.formatDate(customer.lastLoginOnUtc),
        this.formatDate(customer.createdOnUtc),
      ]),
    };
  }

  private activityExportPayload(items: LoginActivity[]): ExportPayload {
    return {
      title: this.t('identity.loginActivity.exportTitle', 'Login Activity Export'),
      fileBaseName: 'identity-login-activity',
      headers: [
        this.t('identity.column.when', 'When'),
        this.t('identity.field.user', 'User'),
        this.t('identity.column.type', 'Type'),
        this.t('identity.column.identifier', 'Identifier'),
        this.t('common.status', 'Status'),
        this.t('identity.column.failure', 'Failure'),
        this.t('identity.column.ip', 'IP'),
        this.t('identity.column.device', 'Device'),
      ],
      rows: items.map(item => [
        this.formatDate(item.createdOnUtc),
        item.fullName || item.customerAccountId || '',
        this.typedValue('loginType', item.loginType),
        item.loginIdentifier || '',
        this.statusLabel(item.loginStatus),
        item.failureReason || '',
        item.ipAddress || '',
        item.deviceId || '',
      ]),
    };
  }

  private sessionsExportPayload(sessions: UserSession[]): ExportPayload {
    return {
      title: this.t('identity.sessions.exportTitle', 'Sessions Export'),
      fileBaseName: 'identity-sessions',
      headers: [
        this.t('identity.field.user', 'User'),
        this.t('identity.column.type', 'Type'),
        this.t('common.status', 'Status'),
        this.t('identity.column.started', 'Started'),
        this.t('identity.column.lastActivity', 'Last Activity'),
        this.t('identity.column.expires', 'Expires'),
        this.t('identity.column.ip', 'IP'),
        this.t('identity.column.device', 'Device'),
        this.t('identity.column.revokeReason', 'Revoke Reason'),
      ],
      rows: sessions.map(session => [
        session.fullName || session.customerAccountId || '',
        this.typedValue('sessionType', session.sessionType),
        this.statusLabel(session.status),
        this.formatDate(session.startedOnUtc),
        this.formatDate(session.lastActivityOnUtc),
        this.formatDate(session.expiresOnUtc),
        session.ipAddress || '',
        session.deviceId || '',
        session.revokeReason || '',
      ]),
    };
  }

  private auditExportPayload(logs: AuditLog[]): ExportPayload {
    return {
      title: this.t('identity.audit.exportTitle', 'Audit Logs Export'),
      fileBaseName: 'identity-audit-logs',
      headers: [
        this.t('identity.column.when', 'When'),
        this.t('identity.column.actor', 'Actor'),
        this.t('identity.column.action', 'Action'),
        this.t('identity.column.entity', 'Entity'),
        this.t('identity.column.entityId', 'Entity Id'),
        this.t('identity.column.details', 'Details'),
        this.t('identity.column.hotel', 'Hotel'),
        this.t('identity.column.ip', 'IP'),
      ],
      rows: logs.map(audit => [
        this.formatDate(audit.createdOnUtc),
        audit.actorName || audit.actorUserId || '',
        audit.action,
        audit.entityName,
        audit.entityId || '',
        this.auditDetail(audit),
        audit.hotelName || '',
        audit.ipAddress || '',
      ]),
    };
  }

  private downloadExport(payload: ExportPayload, format: UserExportFormat, pdfWindow: Window | null = null) {
    if (payload.rows.length === 0) return;

    if (format === 'Excel') {
      this.downloadBlob(['\ufeff', this.exportTableHtml(payload.headers, payload.rows)], 'application/vnd.ms-excel;charset=utf-8;', this.exportFileName(payload.fileBaseName, 'xls'));
      this.toast.set(this.t('identity.toast.exportedFormat', '{name} exported to {format}.', { name: payload.title, format: 'Excel' }));
      return;
    }

    if (format === 'Pdf') {
      this.openExportPdf(payload, pdfWindow);
      return;
    }

    const csv = [payload.headers, ...payload.rows]
      .map(row => row.map(value => this.csvCell(value)).join(','))
      .join('\r\n');
    this.downloadBlob(['\ufeff', csv], 'text/csv;charset=utf-8;', this.exportFileName(payload.fileBaseName, 'csv'));
    this.toast.set(this.t('identity.toast.exportedFormat', '{name} exported to {format}.', { name: payload.title, format: 'CSV' }));
  }

  private openExportPdf(payload: ExportPayload, pdfWindow: Window | null) {
    const printWindow = pdfWindow ?? window.open('', '_blank', 'width=1100,height=800');
    if (!printWindow) {
      this.error.set(this.t('identity.error.exportPopupBlocked', 'Unable to open PDF export window. Please allow pop-ups and try again.'));
      return;
    }

    const generated = new Date().toLocaleString(this.translations.activeLanguage());
    printWindow.document.open();
    printWindow.document.write(`<!doctype html>
      <html>
        <head>
          <meta charset="utf-8">
          <title>${this.htmlCell(payload.title)}</title>
          <style>
            @page { size: landscape; margin: 14mm; }
            body { color: #172033; font-family: Arial, sans-serif; }
            h1 { margin: 0 0 4px; font-size: 20px; }
            p { margin: 0 0 14px; color: #56657a; font-size: 11px; }
            table { width: 100%; border-collapse: collapse; font-size: 9px; }
            th, td { padding: 5px 6px; border: 1px solid #cbd5e1; text-align: left; vertical-align: top; }
            th { background: #173f63; color: #fff; }
            tr:nth-child(even) td { background: #f6f9fc; }
          </style>
        </head>
        <body>
          <h1>${this.htmlCell(payload.title)}</h1>
          <p>${this.htmlCell(this.t('identity.users.generatedOn', 'Generated on {date}', { date: generated }))}</p>
          ${this.exportTableHtml(payload.headers, payload.rows)}
        </body>
      </html>`);
    printWindow.document.close();
    setTimeout(() => {
      printWindow.focus();
      printWindow.print();
    }, 250);
    this.toast.set(this.t('identity.toast.pdfOpened', '{name} PDF export opened.', { name: payload.title }));
  }

  private exportTableHtml(headers: string[], rows: ExportCell[][]) {
    const head = headers.map(header => `<th>${this.htmlCell(header)}</th>`).join('');
    const body = rows.map(row => `<tr>${row.map(value => `<td>${this.htmlCell(value)}</td>`).join('')}</tr>`).join('');
    return `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table>`;
  }

  private downloadBlob(parts: BlobPart[], type: string, fileName: string) {
    const blob = new Blob(parts, { type });
    const link = document.createElement('a');
    const url = URL.createObjectURL(blob);

    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  }

  private exportFileName(baseOrExtension: string, extension?: string) {
    const baseName = extension ? baseOrExtension : 'users-security';
    const fileExtension = extension ?? baseOrExtension;
    return `${baseName}-${new Date().toISOString().slice(0, 10)}.${fileExtension}`;
  }

  private csvCell(value: ExportCell) {
    const text = String(value ?? '');
    return /[",\r\n]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
  }

  private htmlCell(value: ExportCell) {
    return String(value ?? '')
      .replaceAll('&', '&amp;')
      .replaceAll('<', '&lt;')
      .replaceAll('>', '&gt;')
      .replaceAll('"', '&quot;')
      .replaceAll("'", '&#39;');
  }

  private filterPermissions(permissions: Permission[], search: string): Permission[] {
    const term = search.trim().toLowerCase();
    if (!term) return permissions;

    return permissions.filter(permission => [
      permission.permissionCode,
      permission.permissionName,
      permission.moduleName,
      permission.description,
      permission.status,
    ].some(value => (value ?? '').toLowerCase().includes(term)));
  }

  private flattenMenus(menus: MenuPermission[], depth = 0): MenuRow[] {
    return menus.flatMap(menu => [
      { node: menu, depth },
      ...this.flattenMenus(menu.children ?? [], depth + 1),
    ]);
  }

  private filterMenuRows(rows: MenuRow[], search: string): MenuRow[] {
    const term = search.trim().toLowerCase();
    if (!term) return rows;

    return rows.filter(row => [
      row.node.menuName,
      row.node.menuCode,
      row.node.routePath,
      row.node.moduleName,
      row.node.icon,
    ].some(value => (value ?? '').toLowerCase().includes(term)));
  }

  private mapMenus(menus: MenuPermission[], mapper: (menu: MenuPermission) => MenuPermission): MenuPermission[] {
    return menus.map(menu => {
      const mapped = mapper(menu);
      return {
        ...mapped,
        children: this.mapMenus(mapped.children ?? [], mapper),
      };
    });
  }

  private normalizeRoleId(roleId: number | string | null | undefined) {
    if (roleId === null || roleId === undefined || roleId === '') {
      return null;
    }

    const parsed = typeof roleId === 'number' ? roleId : Number(roleId);
    return Number.isFinite(parsed) ? parsed : null;
  }

  private showError(err: unknown, fallback: string) {
    this.error.set(this.errorMessage(err, fallback));
  }

  private errorMessage(err: unknown, fallback: string) {
    const apiError = typeof err === 'object' && err !== null && 'error' in err
      ? (err as { error?: { error?: string; message?: string } }).error
      : null;
    const message = this.apiErrorMessage(apiError);
    const payloadText = this.apiErrorText(apiError);

    if (this.isDuplicateUserNameError(payloadText)) {
      return this.t('identity.error.duplicateUserName', 'A user with this username already exists. Use another username or edit the existing user.');
    }

    if (this.isDuplicateUserEmailError(payloadText)) {
      return this.t('identity.error.duplicateUserEmail', 'A user with this email address already exists. Use another email or edit the existing user.');
    }

    if (this.isDuplicateUserError(payloadText)) {
      return this.t('identity.error.duplicateUser', 'A user with this email or username already exists.');
    }

    return message ?? fallback;
  }

  private apiErrorMessage(apiError: unknown) {
    if (typeof apiError === 'string') return apiError;
    if (typeof apiError !== 'object' || apiError === null) return null;

    const payload = apiError as { error?: unknown; message?: unknown };
    return typeof payload.error === 'string'
      ? payload.error
      : typeof payload.message === 'string'
        ? payload.message
        : null;
  }

  private apiErrorText(apiError: unknown) {
    if (apiError === null || apiError === undefined) return '';
    if (typeof apiError === 'string') return apiError;
    if (typeof apiError !== 'object') return String(apiError);

    const payload = apiError as { error?: unknown; message?: unknown; messageCode?: unknown; errors?: unknown };
    const values = [payload.error, payload.message, payload.messageCode]
      .filter((value): value is string => typeof value === 'string');

    if (Array.isArray(payload.errors)) {
      for (const item of payload.errors) {
        if (typeof item === 'object' && item !== null) {
          const detail = item as { code?: unknown; field?: unknown; message?: unknown };
          values.push(...[detail.code, detail.field, detail.message].filter((value): value is string => typeof value === 'string'));
        }
      }
    } else if (typeof payload.errors === 'object' && payload.errors !== null) {
      for (const [field, messages] of Object.entries(payload.errors as Record<string, unknown>)) {
        values.push(field);
        if (Array.isArray(messages)) {
          values.push(...messages.filter((value): value is string => typeof value === 'string'));
        }
      }
    }

    return values.join(' ');
  }

  private isDuplicateUserEmailError(text: string) {
    return /uq_users_email|ux_users_normalizedemail|normalizedemail/i.test(text) ||
      (/duplicate|already exists|duplicate_record/i.test(text) && /email/i.test(text));
  }

  private isDuplicateUserNameError(text: string) {
    return /ux_users_normalizedusername|normalizedusername/i.test(text) ||
      (/duplicate|already exists|duplicate_record/i.test(text) && /user\s*name|username/i.test(text));
  }

  private isDuplicateUserError(text: string) {
    return /duplicate_record|cannot insert duplicate key|duplicate key|unique key constraint/i.test(text);
  }
}

function pageSizeOptions(preferredPageSize: number) {
  return Array.from(new Set([10, 25, 50, 100, preferredPageSize])).sort((first, second) => first - second);
}

function dashKey(value: string | null | undefined) {
  return (value ?? '')
    .replace(/([a-z0-9])([A-Z])/g, '$1-$2')
    .replace(/[^a-zA-Z0-9]+/g, '-')
    .replace(/-+/g, '-')
    .replace(/^-|-$/g, '')
    .toLowerCase();
}

function enumKey(value: string | null | undefined) {
  return dashKey(value).replace(/-([a-z0-9])/g, (_, char: string) => char.toUpperCase());
}

function hierarchyToken(value: string | null | undefined) {
  return (value ?? '').replace(/[^a-zA-Z0-9]+/g, '').toUpperCase();
}

function readableValue(value: string | null | undefined) {
  if (!value) {
    return '-';
  }

  return value
    .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
    .replace(/[_-]+/g, ' ')
    .replace(/\s+/g, ' ')
    .trim();
}
