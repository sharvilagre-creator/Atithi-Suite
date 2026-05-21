import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs/operators';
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
import { TranslationService } from '../../core/services/translation.service';

type IdentityTab =
  | 'users'
  | 'roles'
  | 'permissions'
  | 'role-permissions'
  | 'menu-permissions'
  | 'hotel-access'
  | 'customers'
  | 'login-activity'
  | 'sessions'
  | 'audit';

interface PermissionGroup {
  moduleName: string;
  permissions: Permission[];
}

interface MenuRow {
  node: MenuPermission;
  depth: number;
}

@Component({
  selector: 'app-identity-access-page',
  standalone: true,
  imports: [CommonModule, FormsModule, HasPermissionDirective],
  template: `
    <section class="mainTable-right identity-surface">
      <section class="legacy-client-title-row identity-title-row">
        <h3>{{ t('identity.title', 'USER & SECURITY') }}</h3>
        <span>{{ t('identity.subtitle', 'Identity, roles, permissions, menus, hotel access, sessions, and audit controls.') }}</span>
      </section>

      <section class="identity-summary-grid">
        <article class="identity-metric">
          <span>{{ t('identity.metric.users', 'Users') }}</span>
          <strong>{{ userTotal() }}</strong>
        </article>
        <article class="identity-metric">
          <span>{{ t('identity.metric.roles', 'Roles') }}</span>
          <strong>{{ roles().length }}</strong>
        </article>
        <article class="identity-metric">
          <span>{{ t('identity.metric.permissions', 'Permissions') }}</span>
          <strong>{{ permissions().length }}</strong>
        </article>
        <article class="identity-metric">
          <span>{{ t('identity.metric.sessions', 'Sessions') }}</span>
          <strong>{{ sessionTotal() }}</strong>
        </article>
      </section>

      <section class="legacy-client-panel identity-panel">
        <nav class="identity-tabs" [attr.aria-label]="t('identity.tabs.aria', 'User and Security')">
          @for (tab of tabs; track tab.id) {
            <button type="button" [class.active]="activeTab() === tab.id" (click)="setActiveTab(tab.id)">
              {{ tabLabel(tab) }}
            </button>
          }
        </nav>

        <section class="identity-body">
          @if (toast()) {
            <section class="identity-toast">{{ toast() }}</section>
          }
          @if (error()) {
            <section class="identity-error">{{ error() }}</section>
          }

          @switch (activeTab()) {
            @case ('users') {
              <section class="identity-panel-stack">
                <header class="amenity-panel-toolbar identity-toolbar">
                  <label class="amenity-toolbar-field">
                    <span>{{ t('common.search', 'Search') }}</span>
                    <input class="amenity-input" type="search" [ngModel]="userSearch()" [placeholder]="t('identity.users.searchPlaceholder', 'Search users')" (ngModelChange)="userSearch.set($event)" (keyup.enter)="loadUsers()" />
                  </label>
                  <label class="amenity-toolbar-field">
                    <span>{{ t('identity.field.userType', 'User Type') }}</span>
                    <select class="amenity-select" [ngModel]="userTypeFilter()" (ngModelChange)="userTypeFilter.set($event)">
                      <option value="">{{ t('identity.filter.allTypes', 'All Types') }}</option>
                      @for (type of userTypes; track type) {
                        <option [value]="type">{{ userTypeLabel(type) }}</option>
                      }
                    </select>
                  </label>
                  <label class="amenity-toolbar-field">
                    <span>{{ t('common.status', 'Status') }}</span>
                    <select class="amenity-select" [ngModel]="userStatusFilter()" (ngModelChange)="userStatusFilter.set($event)">
                      <option value="">{{ t('identity.filter.allStatus', 'All Status') }}</option>
                      @for (status of userStatuses; track status) {
                        <option [value]="status">{{ statusLabel(status) }}</option>
                      }
                    </select>
                  </label>
                  <section class="toolbar-actions">
                    <button type="button" class="amenity-primary-button" (click)="loadUsers()">{{ t('common.search', 'Search') }}</button>
                    <button *appHasPermission="'user.manage'" type="button" class="amenity-primary-button" (click)="openUserEditor()">{{ t('identity.users.addUser', 'Add User') }}</button>
                  </section>
                </header>

                @if (userEditorOpen()) {
                  <section class="identity-editor">
                    <header>
                      <h4>{{ editingUserId() ? t('identity.users.editUser', 'Edit User') : t('identity.users.addUser', 'Add User') }}</h4>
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
                          @for (type of userTypes; track type) {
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
                    <section class="identity-check-grid">
                      @for (role of roles(); track role.roleId) {
                        <label class="identity-check">
                          <input type="checkbox" [checked]="isUserRoleSelected(role.roleId)" (change)="toggleUserRole(role.roleId, $any($event.target).checked)" />
                          <span>{{ role.roleName }}</span>
                        </label>
                      }
                    </section>
                    <section class="identity-editor-actions">
                      <button type="button" class="amenity-cancel-button" (click)="closeUserEditor()">{{ t('common.cancel', 'Cancel') }}</button>
                      <button type="button" class="amenity-primary-button" [disabled]="saving()" (click)="saveUser()">{{ t('identity.users.saveUser', 'Save User') }}</button>
                    </section>
                  </section>
                }

                @if (loading()) {
                  <section class="amenity-loading"><span class="amenity-spinner" [attr.aria-label]="t('identity.users.loadingUsers', 'Loading users')"></span></section>
                } @else {
                  <section class="amenity-table-wrap">
                    <section class="amenity-table-scroll identity-table-scroll">
                      <table class="amenity-grid identity-user-grid">
                        <thead>
                          <tr>
                            <th>{{ t('identity.column.fullName', 'Full Name') }}</th>
                            <th>{{ t('identity.column.username', 'Username') }}</th>
                            <th>{{ t('identity.column.email', 'Email') }}</th>
                            <th>{{ t('identity.column.mobile', 'Mobile') }}</th>
                            <th>{{ t('identity.column.userType', 'User Type') }}</th>
                            <th>{{ t('identity.column.roles', 'Roles') }}</th>
                            <th>{{ t('identity.column.primaryHotel', 'Primary Hotel') }}</th>
                            <th>{{ t('identity.column.department', 'Department') }}</th>
                            <th>{{ t('common.status', 'Status') }}</th>
                            <th>{{ t('identity.column.lastLogin', 'Last Login') }}</th>
                            <th>{{ t('common.actions', 'Actions') }}</th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (user of users(); track user.userId) {
                            <tr>
                              <td><strong>{{ user.fullName }}</strong></td>
                              <td>{{ user.userName || '-' }}</td>
                              <td>{{ user.email || '-' }}</td>
                              <td>{{ user.mobileNumber || '-' }}</td>
                              <td>{{ userTypeLabel(user.userType) }}</td>
                              <td>{{ user.roles || '-' }}</td>
                              <td>{{ user.primaryHotel || '-' }}</td>
                              <td>{{ user.department || '-' }}</td>
                              <td><span class="identity-status" [class.attention]="user.status === 'Locked' || user.status === 'Blocked'">{{ statusLabel(user.status) }}</span></td>
                              <td>{{ formatDate(user.lastLoginOnUtc) }}</td>
                              <td class="identity-actions-cell">
                                <section class="identity-actions" [attr.aria-label]="t('identity.users.userActions', 'User actions')">
                                  <button type="button" class="amenity-row-action" (click)="openUserEditor(user)">{{ t('common.edit', 'Edit') }}</button>
                                  <button type="button" class="amenity-row-action" (click)="selectHotelUser(user.userId, true)">{{ t('identity.action.hotels', 'Hotels') }}</button>
                                  <button type="button" class="amenity-row-action" (click)="resetPassword(user)">{{ t('common.reset', 'Reset') }}</button>
                                  @if (user.status === 'Locked') {
                                    <button type="button" class="amenity-row-action" (click)="unlockUser(user.userId)">{{ t('identity.action.unlock', 'Unlock') }}</button>
                                  } @else {
                                    <button type="button" class="amenity-row-action warn" (click)="lockUser(user.userId)">{{ t('identity.action.lock', 'Lock') }}</button>
                                  }
                                </section>
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </section>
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
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-role-grid">
                      <thead>
                        <tr><th>{{ t('identity.column.roleCode', 'Role Code') }}</th><th>{{ t('identity.column.roleName', 'Role Name') }}</th><th>{{ t('common.description', 'Description') }}</th><th>{{ t('identity.column.systemRole', 'System Role') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('identity.metric.users', 'Users') }}</th><th>{{ t('identity.metric.permissions', 'Permissions') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
                      </thead>
                      <tbody>
                        @for (role of roles(); track role.roleId) {
                          <tr>
                            <td>{{ role.roleCode }}</td>
                            <td><strong>{{ role.roleName }}</strong></td>
                            <td>{{ role.description || '-' }}</td>
                            <td>{{ yesNo(role.isSystemRole) }}</td>
                            <td>{{ statusLabel(role.status) }}</td>
                            <td>{{ role.userCount }}</td>
                            <td>{{ role.permissionCount }}</td>
                            <td><button type="button" class="amenity-row-action" (click)="editRole(role)">{{ t('common.edit', 'Edit') }}</button></td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                </section>
              </section>
            }

            @case ('permissions') {
              <section class="identity-panel-stack">
                <header class="identity-catalog-toolbar">
                  <label class="amenity-toolbar-field">
                    <span>{{ t('identity.permissions.searchPermissions', 'Search Permissions') }}</span>
                    <input class="amenity-input" type="search" [ngModel]="permissionSearch()" [placeholder]="t('identity.permissions.searchPlaceholder', 'Search code, name, or module')" (ngModelChange)="permissionSearch.set($event)" />
                  </label>
                  <section class="identity-catalog-totals" [attr.aria-label]="t('identity.permissions.catalogTotals', 'Permission catalog totals')">
                    <span><strong>{{ visiblePermissionGroups().length }}</strong> {{ t('identity.count.modules', 'modules') }}</span>
                    <span><strong>{{ visiblePermissionCount() }}</strong> {{ t('identity.count.permissions', 'permissions') }}</span>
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
                      <input class="amenity-input" type="search" [ngModel]="rolePermissionSearch()" [placeholder]="t('identity.rolePermissions.searchPlaceholder', 'Search role permissions')" (ngModelChange)="rolePermissionSearch.set($event)" />
                    </label>
                    <section class="identity-catalog-totals" [attr.aria-label]="t('identity.rolePermissions.totals', 'Role permission totals')">
                      <span><strong>{{ selectedRolePermissionCount() }}</strong> {{ t('identity.count.selected', 'selected') }}</span>
                      <span><strong>{{ rolePermissionTotalCount() }}</strong> {{ t('identity.count.total', 'total') }}</span>
                    </section>
                  </section>
                  <section class="identity-toolbar-actions">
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
                      <input class="amenity-input" type="search" [ngModel]="menuPermissionSearch()" [placeholder]="t('identity.menuPermissions.searchPlaceholder', 'Search menu, code, or route')" (ngModelChange)="menuPermissionSearch.set($event)" />
                    </label>
                    <section class="identity-catalog-totals" [attr.aria-label]="t('identity.menuPermissions.totals', 'Menu permission totals')">
                      <span><strong>{{ grantedMenuActionCount() }}</strong> {{ t('identity.count.granted', 'granted') }}</span>
                      <span><strong>{{ menuActionTotalCount() }}</strong> {{ t('identity.count.actions', 'actions') }}</span>
                    </section>
                  </section>
                  <section class="identity-toolbar-actions">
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
                        <tr><th>{{ t('identity.column.menu', 'Menu') }}</th><th>{{ t('identity.column.route', 'Route') }}</th><th>{{ t('identity.column.granted', 'Granted') }}</th><th>{{ menuFlagLabel('canView') }}</th><th>{{ menuFlagLabel('canAdd') }}</th><th>{{ menuFlagLabel('canEdit') }}</th><th>{{ menuFlagLabel('canDelete') }}</th><th>{{ menuFlagLabel('canApprove') }}</th><th>{{ menuFlagLabel('canExport') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr>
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
                        }
                      </tbody>
                    </table>
                  </section>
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
                        @for (user of users(); track user.userId) {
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
                          <tr><th>{{ t('identity.column.hotel', 'Hotel') }}</th><th>{{ t('identity.column.access', 'Access') }}</th><th>{{ t('identity.column.primary', 'Primary') }}</th><th>{{ t('identity.column.employeeId', 'Employee Id') }}</th><th>{{ t('identity.column.department', 'Department') }}</th><th>{{ t('identity.column.designation', 'Designation') }}</th><th>{{ t('common.status', 'Status') }}</th></tr>
                        </thead>
                        <tbody>
                          @for (hotel of hotelAccess(); track hotel.hotelId) {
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
                              <td><input class="identity-cell-input" [ngModel]="hotel.employeeId" [placeholder]="t('identity.placeholder.employeeId', 'Employee ID')" (ngModelChange)="updateHotelField(hotel.hotelId, 'employeeId', $event)" /></td>
                              <td>{{ hotel.departmentName || '-' }}</td>
                              <td><input class="identity-cell-input" [ngModel]="hotel.designation" [placeholder]="t('identity.placeholder.designation', 'Designation')" (ngModelChange)="updateHotelField(hotel.hotelId, 'designation', $event)" /></td>
                              <td><span class="identity-status" [class.attention]="hotel.status !== 'Active'">{{ statusLabel(hotel.status) }}</span></td>
                            </tr>
                          } @empty {
                            <tr>
                              <td colspan="7">
                                <section class="identity-empty-state">{{ t('identity.hotelAccess.noHotels', 'No hotels are available for access mapping.') }}</section>
                              </td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    </section>
                  </section>
                } @else {
                  <section class="identity-empty-state">{{ t('identity.hotelAccess.selectUserEmpty', 'Select a user to manage hotel access.') }}</section>
                }
              </section>
            }

            @case ('customers') {
              <section class="identity-panel-stack identity-customer-accounts">
                <header class="identity-role-permission-toolbar identity-customer-toolbar">
                  <section class="identity-toolbar-row identity-customer-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.customers.searchAccounts', 'Search Accounts') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="customerSearch()" [placeholder]="t('identity.customers.searchPlaceholder', 'Search email or mobile')" (ngModelChange)="customerSearch.set($event)" (keyup.enter)="loadCustomers()" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('common.status', 'Status') }}</span>
                      <select class="amenity-select" [ngModel]="customerStatus()" (ngModelChange)="customerStatus.set($event)">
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
                      <button type="button" class="amenity-primary-button" (click)="loadCustomers()">{{ t('common.search', 'Search') }}</button>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-customer-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-customer-grid">
                      <thead><tr><th>{{ t('identity.column.account', 'Account') }}</th><th>{{ t('identity.column.mobile', 'Mobile') }}</th><th>{{ t('identity.column.emailVerified', 'Email Verified') }}</th><th>{{ t('identity.column.mobileVerified', 'Mobile Verified') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('identity.column.lastLogin', 'Last Login') }}</th><th>{{ t('identity.column.created', 'Created') }}</th></tr></thead>
                      <tbody>
                        @for (customer of customerAccounts(); track customer.customerAccountId) {
                          <tr>
                            <td>
                              <strong>{{ customer.email || t('identity.customers.emailNotProvided', 'Email not provided') }}</strong>
                              <span>{{ customerAccountLinkLabel(customer) }}</span>
                            </td>
                            <td>{{ customer.mobileNumber || '-' }}</td>
                            <td><span class="identity-verify-badge" [class.verified]="customer.isEmailVerified">{{ verifyLabel(customer.isEmailVerified) }}</span></td>
                            <td><span class="identity-verify-badge" [class.verified]="customer.isMobileVerified">{{ verifyLabel(customer.isMobileVerified) }}</span></td>
                            <td><span class="identity-status" [class.attention]="customer.status !== 'Active'">{{ statusLabel(customer.status) }}</span></td>
                            <td>{{ formatDate(customer.lastLoginOnUtc) }}</td>
                            <td>{{ formatDate(customer.createdOnUtc) }}</td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="7">
                              <section class="identity-empty-state">{{ t('identity.customers.empty', 'No customer accounts match the current filters.') }}</section>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                </section>
              </section>
            }

            @case ('login-activity') {
              <section class="identity-panel-stack identity-login-activity">
                <header class="identity-role-permission-toolbar identity-activity-toolbar">
                  <section class="identity-toolbar-row identity-activity-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.loginActivity.searchActivity', 'Search Activity') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="activitySearch()" [placeholder]="t('identity.loginActivity.searchPlaceholder', 'Search user, identifier, IP, or device')" (ngModelChange)="activitySearch.set($event)" (keyup.enter)="loadLoginActivity()" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('common.status', 'Status') }}</span>
                      <select class="amenity-select" [ngModel]="activityStatus()" (ngModelChange)="activityStatus.set($event)">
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
                      <button type="button" class="amenity-primary-button" (click)="loadLoginActivity()">{{ t('common.search', 'Search') }}</button>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-activity-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-log-grid">
                      <thead><tr><th>{{ t('identity.column.when', 'When') }}</th><th>{{ t('identity.field.user', 'User') }}</th><th>{{ t('identity.column.type', 'Type') }}</th><th>{{ t('identity.column.identifier', 'Identifier') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('identity.column.failure', 'Failure') }}</th><th>{{ t('identity.column.ip', 'IP') }}</th><th>{{ t('identity.column.device', 'Device') }}</th></tr></thead>
                      <tbody>
                        @for (item of loginActivity(); track item.id) {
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
                </section>
              </section>
            }

            @case ('sessions') {
              <section class="identity-panel-stack identity-active-sessions">
                <header class="identity-role-permission-toolbar identity-session-toolbar">
                  <section class="identity-toolbar-row identity-session-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.sessions.searchSessions', 'Search Sessions') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="sessionSearch()" [placeholder]="t('identity.sessions.searchPlaceholder', 'Search user, IP, or device')" (ngModelChange)="sessionSearch.set($event)" (keyup.enter)="loadSessions()" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('common.status', 'Status') }}</span>
                      <select class="amenity-select" [ngModel]="sessionStatus()" (ngModelChange)="sessionStatus.set($event)">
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
                      <button type="button" class="amenity-primary-button" (click)="loadSessions()">{{ t('common.search', 'Search') }}</button>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-session-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-session-grid">
                      <thead><tr><th>{{ t('identity.field.user', 'User') }}</th><th>{{ t('identity.column.type', 'Type') }}</th><th>{{ t('common.status', 'Status') }}</th><th>{{ t('identity.column.started', 'Started') }}</th><th>{{ t('identity.column.lastActivity', 'Last Activity') }}</th><th>{{ t('identity.column.expires', 'Expires') }}</th><th>{{ t('identity.column.ip', 'IP') }}</th><th>{{ t('common.actions', 'Actions') }}</th></tr></thead>
                      <tbody>
                        @for (session of sessions(); track session.sessionId) {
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
                </section>
              </section>
            }

            @case ('audit') {
              <section class="identity-panel-stack identity-login-activity identity-audit-logs">
                <header class="identity-role-permission-toolbar identity-activity-toolbar">
                  <section class="identity-toolbar-row identity-activity-toolbar-row">
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.audit.searchAudit', 'Search Audit') }}</span>
                      <input class="amenity-input" type="search" [ngModel]="auditSearch()" [placeholder]="t('identity.audit.searchPlaceholder', 'Search actor, entity, hotel, or IP')" (ngModelChange)="auditSearch.set($event)" (keyup.enter)="loadAudit()" />
                    </label>
                    <label class="amenity-toolbar-field">
                      <span>{{ t('identity.column.action', 'Action') }}</span>
                      <input class="amenity-input" [ngModel]="auditAction()" [placeholder]="t('identity.audit.actionPlaceholder', 'Filter action')" (ngModelChange)="auditAction.set($event)" (keyup.enter)="loadAudit()" />
                    </label>
                    <section class="identity-catalog-totals identity-activity-totals" [attr.aria-label]="t('identity.audit.totals', 'Audit log totals')">
                      <span><strong>{{ auditTotal() }}</strong> {{ t('identity.count.events', 'events') }}</span>
                      <span><strong>{{ auditActionCount() }}</strong> {{ t('identity.count.actions', 'actions') }}</span>
                      <span><strong>{{ hotelScopedAuditCount() }}</strong> {{ t('identity.count.hotelScoped', 'hotel scoped') }}</span>
                    </section>
                    <section class="identity-toolbar-actions identity-activity-actions">
                      <button type="button" class="amenity-secondary-button" (click)="resetAuditFilters()">{{ t('common.reset', 'Reset') }}</button>
                      <button type="button" class="amenity-primary-button" (click)="loadAudit()">{{ t('common.search', 'Search') }}</button>
                    </section>
                  </section>
                </header>

                <section class="amenity-table-wrap identity-activity-wrap">
                  <section class="amenity-table-scroll identity-table-scroll">
                    <table class="amenity-grid identity-log-grid">
                      <thead><tr><th>{{ t('identity.column.when', 'When') }}</th><th>{{ t('identity.column.actor', 'Actor') }}</th><th>{{ t('identity.column.action', 'Action') }}</th><th>{{ t('identity.column.entity', 'Entity') }}</th><th>{{ t('identity.column.entityId', 'Entity Id') }}</th><th>{{ t('identity.column.hotel', 'Hotel') }}</th><th>{{ t('identity.column.ip', 'IP') }}</th></tr></thead>
                      <tbody>
                        @for (audit of auditLogs(); track audit.auditLogId) {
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
                            <td>{{ audit.hotelName || '-' }}</td>
                            <td><span class="identity-code-text">{{ audit.ipAddress || '-' }}</span></td>
                          </tr>
                        } @empty {
                          <tr>
                            <td colspan="7">
                              <section class="identity-empty-state">{{ t('identity.audit.empty', 'No audit logs match the current filters.') }}</section>
                            </td>
                          </tr>
                        }
                      </tbody>
                    </table>
                  </section>
                </section>
              </section>
            }
          }
        </section>
      </section>
    </section>
  `,
  styles: [`:host { display: contents; }`],
})
export class IdentityAccessPageComponent implements OnInit {
  private readonly identity = inject(IdentityAccessService);
  private readonly translations = inject(TranslationService);

  readonly tabs: Array<{ id: IdentityTab; labelKey: string; label: string }> = [
    { id: 'users', labelKey: 'identity.tab.users', label: 'Users' },
    { id: 'roles', labelKey: 'identity.tab.roles', label: 'Roles' },
    { id: 'permissions', labelKey: 'identity.tab.permissions', label: 'Permissions' },
    { id: 'role-permissions', labelKey: 'identity.tab.rolePermissions', label: 'Role Permissions' },
    { id: 'menu-permissions', labelKey: 'identity.tab.menuPermissions', label: 'Menu Permissions' },
    { id: 'hotel-access', labelKey: 'identity.tab.hotelAccess', label: 'Hotel Access' },
    { id: 'customers', labelKey: 'identity.tab.customerAccounts', label: 'Customer Accounts' },
    { id: 'login-activity', labelKey: 'identity.tab.loginActivity', label: 'Login Activity' },
    { id: 'sessions', labelKey: 'identity.tab.activeSessions', label: 'Active Sessions' },
    { id: 'audit', labelKey: 'identity.tab.auditLogs', label: 'Audit Logs' },
  ];
  readonly userTypes = ['SuperAdmin', 'Owner', 'HotelAdmin', 'Manager', 'Staff', 'Customer', 'ApiClient'];
  readonly userStatuses = ['Active', 'Inactive', 'Locked', 'Pending', 'Blocked'];
  readonly customerStatuses = ['Active', 'Inactive', 'Blocked'];
  readonly activityStatuses = ['Success', 'Failed', 'Locked', 'Blocked'];
  readonly sessionStatuses = ['Active', 'Expired', 'Revoked'];
  readonly menuFlags: MenuPermissionFlag[] = ['canView', 'canAdd', 'canEdit', 'canDelete', 'canApprove', 'canExport'];

  readonly activeTab = signal<IdentityTab>('users');
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly error = signal('');
  readonly toast = signal('');

  readonly users = signal<SecurityUser[]>([]);
  readonly userTotal = signal(0);
  readonly roles = signal<SecurityRole[]>([]);
  readonly permissions = signal<Permission[]>([]);
  readonly rolePermissions = signal<Permission[]>([]);
  readonly menus = signal<MenuPermission[]>([]);
  readonly roleMenus = signal<MenuPermission[]>([]);
  readonly hotelAccess = signal<HotelAccess[]>([]);
  readonly customerAccounts = signal<CustomerAccount[]>([]);
  readonly customerTotal = signal(0);
  readonly loginActivity = signal<LoginActivity[]>([]);
  readonly loginActivityTotal = signal(0);
  readonly sessions = signal<UserSession[]>([]);
  readonly sessionTotal = signal(0);
  readonly auditLogs = signal<AuditLog[]>([]);
  readonly auditTotal = signal(0);

  readonly userSearch = signal('');
  readonly userTypeFilter = signal('');
  readonly userStatusFilter = signal('');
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
  readonly userEditorOpen = signal(false);
  readonly editingUserId = signal<string | null>(null);
  readonly editingRoleId = signal<number | null>(null);

  userDraft: SecurityUserSaveRequest = this.emptyUserDraft();
  roleDraft: SecurityRoleSaveRequest = this.emptyRoleDraft();

  readonly allPermissionGroups = computed(() => this.groupPermissions(this.permissions()));
  readonly visiblePermissionGroups = computed(() => this.groupPermissions(this.filterPermissions(this.permissions(), this.permissionSearch())));
  readonly visiblePermissionCount = computed(() => this.visiblePermissionGroups().reduce((total, group) => total + group.permissions.length, 0));
  readonly rolePermissionGroups = computed(() => this.groupPermissions(this.rolePermissions()));
  readonly visibleRolePermissionGroups = computed(() => this.groupPermissions(this.filterPermissions(this.rolePermissions(), this.rolePermissionSearch())));
  readonly selectedRolePermissionCount = computed(() => this.rolePermissions().filter(permission => permission.canAccess).length);
  readonly rolePermissionTotalCount = computed(() => this.rolePermissions().length);
  readonly menuRows = computed(() => this.flattenMenus(this.roleMenus()));
  readonly visibleMenuRows = computed(() => this.filterMenuRows(this.menuRows(), this.menuPermissionSearch()));
  readonly grantedMenuActionCount = computed(() => this.menuRows().reduce((total, row) => total + this.selectedMenuFlagCount(row.node), 0));
  readonly menuActionTotalCount = computed(() => this.menuRows().length * this.menuFlags.length);
  readonly selectedHotelAccessUser = computed(() => this.users().find(user => user.userId === this.hotelAccessUserId()) ?? null);
  readonly accessibleHotelCount = computed(() => this.hotelAccess().filter(hotel => hotel.canAccessHotel).length);
  readonly primaryHotelName = computed(() => this.hotelAccess().find(hotel => hotel.isPrimaryHotel)?.hotelName ?? '');
  readonly emailVerifiedCustomerCount = computed(() => this.customerAccounts().filter(customer => customer.isEmailVerified).length);
  readonly mobileVerifiedCustomerCount = computed(() => this.customerAccounts().filter(customer => customer.isMobileVerified).length);
  readonly successfulLoginCount = computed(() => this.loginActivity().filter(item => item.loginStatus === 'Success').length);
  readonly riskyLoginCount = computed(() => this.loginActivity().filter(item => item.loginStatus !== 'Success').length);
  readonly activeSessionCount = computed(() => this.sessions().filter(session => session.status === 'Active').length);
  readonly revokedSessionCount = computed(() => this.sessions().filter(session => session.status === 'Revoked').length);
  readonly auditActionCount = computed(() => new Set(this.auditLogs().map(audit => audit.action)).size);
  readonly hotelScopedAuditCount = computed(() => this.auditLogs().filter(audit => audit.hotelId || audit.hotelName).length);

  ngOnInit() {
    this.loadUsers();
    this.loadRoles();
    this.loadPermissions();
    this.loadMenus();
  }

  t(key: string, fallback: string, params?: Record<string, string | number>) {
    return this.translations.translateOrDefault(key, fallback, params);
  }

  tabLabel(tab: { labelKey: string; label: string }) {
    return this.t(tab.labelKey, tab.label);
  }

  userTypeLabel(value?: string | null) {
    return this.t(`identity.userType.${enumKey(value)}`, readableValue(value));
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

    if (tab === 'users') this.loadUsers();
    if (tab === 'roles') this.loadRoles();
    if (tab === 'permissions') this.loadPermissions();
    if (tab === 'role-permissions') this.loadRolePermissions();
    if (tab === 'menu-permissions') this.loadRoleMenus();
    if (tab === 'customers') this.loadCustomers();
    if (tab === 'login-activity') this.loadLoginActivity();
    if (tab === 'sessions') this.loadSessions();
    if (tab === 'audit') this.loadAudit();
  }

  loadUsers() {
    this.loading.set(true);
    this.identity.listUsers({
      search: this.userSearch(),
      userType: this.userTypeFilter(),
      status: this.userStatusFilter(),
      pageNumber: 1,
      pageSize: 50,
    })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.users.set(res.items);
          this.userTotal.set(res.totalCount);
          if (!this.hotelAccessUserId() && res.items.length > 0) {
            this.hotelAccessUserId.set(res.items[0].userId);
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
        if (!this.rolePermissionRoleId()) this.rolePermissionRoleId.set(firstRole);
        if (!this.menuPermissionRoleId()) this.menuPermissionRoleId.set(firstRole);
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
    this.editingUserId.set(user?.userId ?? null);
    this.userDraft = user ? {
      fullName: user.fullName,
      userType: user.userType,
      userName: user.userName ?? user.email,
      email: user.email,
      mobileNumber: user.mobileNumber,
      password: null,
      isMfaEnabled: false,
      status: user.status,
      roleIds: this.roleIdsFromText(user.roles),
    } : this.emptyUserDraft();
    this.userEditorOpen.set(true);
  }

  closeUserEditor() {
    this.userEditorOpen.set(false);
    this.editingUserId.set(null);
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
        this.loadUsers();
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

  lockUser(userId: string) {
    this.identity.lockUser(userId).subscribe({
      next: () => {
        this.toast.set(this.t('identity.toast.userLocked', 'User locked.'));
        this.loadUsers();
      },
      error: err => this.showError(err, this.t('identity.error.lockUser', 'Unable to lock user.')),
    });
  }

  unlockUser(userId: string) {
    this.identity.unlockUser(userId).subscribe({
      next: () => {
        this.toast.set(this.t('identity.toast.userUnlocked', 'User unlocked.'));
        this.loadUsers();
      },
      error: err => this.showError(err, this.t('identity.error.unlockUser', 'Unable to unlock user.')),
    });
  }

  resetPassword(user: SecurityUser) {
    const temporaryPassword = window.prompt(this.t('identity.prompt.temporaryPassword', 'Temporary password for {name}', { name: user.fullName }));
    if (!temporaryPassword) return;

    this.identity.resetUserPassword(user.userId, temporaryPassword).subscribe({
      next: () => this.toast.set(this.t('identity.toast.passwordReset', 'Temporary password saved and sessions revoked.')),
      error: err => this.showError(err, this.t('identity.error.resetPassword', 'Unable to reset password.')),
    });
  }

  editRole(role: SecurityRole) {
    this.editingRoleId.set(role.roleId);
    this.roleDraft = {
      roleCode: role.roleCode,
      roleName: role.roleName,
      description: role.description,
      isSystemRole: role.isSystemRole,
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

  changeRolePermissionRole(roleId: number | null) {
    this.rolePermissionRoleId.set(roleId);
    this.loadRolePermissions();
  }

  loadRolePermissions() {
    const roleId = this.rolePermissionRoleId() ?? this.roles()[0]?.roleId;
    if (!roleId) return;
    this.rolePermissionRoleId.set(roleId);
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

  changeMenuPermissionRole(roleId: number | null) {
    this.menuPermissionRoleId.set(roleId);
    this.loadRoleMenus();
  }

  loadRoleMenus() {
    const roleId = this.menuPermissionRoleId() ?? this.roles()[0]?.roleId;
    if (!roleId) return;
    this.menuPermissionRoleId.set(roleId);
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
    if (switchTab) this.activeTab.set('hotel-access');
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

  updateHotelField(hotelId: string, field: 'employeeId' | 'designation', value: string) {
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

  loadCustomers() {
    this.loading.set(true);
    this.identity.listCustomerAccounts({ search: this.customerSearch(), status: this.customerStatus(), pageNumber: 1, pageSize: 50 })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.customerAccounts.set(res.items);
          this.customerTotal.set(res.totalCount);
        },
        error: err => this.showError(err, this.t('identity.error.loadCustomers', 'Unable to load customer accounts.')),
      });
  }

  resetCustomerFilters() {
    this.customerSearch.set('');
    this.customerStatus.set('');
    this.loadCustomers();
  }

  loadLoginActivity() {
    this.loading.set(true);
    this.identity.listLoginActivity({ search: this.activitySearch(), status: this.activityStatus(), pageNumber: 1, pageSize: 50 })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.loginActivity.set(res.items);
          this.loginActivityTotal.set(res.totalCount);
        },
        error: err => this.showError(err, this.t('identity.error.loadLoginActivity', 'Unable to load login activity.')),
      });
  }

  resetActivityFilters() {
    this.activitySearch.set('');
    this.activityStatus.set('');
    this.loadLoginActivity();
  }

  loadSessions() {
    this.loading.set(true);
    this.identity.listActiveSessions({ search: this.sessionSearch(), status: this.sessionStatus(), pageNumber: 1, pageSize: 50 })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.sessions.set(res.items);
          this.sessionTotal.set(res.totalCount);
        },
        error: err => this.showError(err, this.t('identity.error.loadSessions', 'Unable to load sessions.')),
      });
  }

  resetSessionFilters() {
    this.sessionSearch.set('');
    this.sessionStatus.set('');
    this.loadSessions();
  }

  revokeSession(session: UserSession) {
    const reason = window.prompt(this.t('identity.prompt.revokeReason', 'Revoke reason')) ?? this.t('identity.prompt.revokedFromUserSecurity', 'Revoked from User & Security');
    if (!reason) return;
    this.identity.revokeSession(session.sessionId, reason).subscribe({
      next: () => {
        this.toast.set(this.t('identity.toast.sessionRevoked', 'Session revoked.'));
        this.loadSessions();
      },
      error: err => this.showError(err, this.t('identity.error.revokeSession', 'Unable to revoke session.')),
    });
  }

  loadAudit() {
    this.loading.set(true);
    this.identity.listAuditLogs({ search: this.auditSearch(), action: this.auditAction(), pageNumber: 1, pageSize: 50 })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: res => {
          this.auditLogs.set(res.items);
          this.auditTotal.set(res.totalCount);
        },
        error: err => this.showError(err, this.t('identity.error.loadAuditLogs', 'Unable to load audit logs.')),
      });
  }

  resetAuditFilters() {
    this.auditSearch.set('');
    this.auditAction.set('');
    this.loadAudit();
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

  private groupPermissions(permissions: Permission[]): PermissionGroup[] {
    const groups = new Map<string, Permission[]>();

    for (const permission of permissions) {
      const key = permission.moduleName || 'General';
      groups.set(key, [...(groups.get(key) ?? []), permission]);
    }

    return Array.from(groups.entries()).map(([moduleName, items]) => ({
      moduleName,
      permissions: items.sort((a, b) => a.displayOrder - b.displayOrder || a.permissionCode.localeCompare(b.permissionCode)),
    })).sort((a, b) => a.moduleName.localeCompare(b.moduleName));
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

  private showError(err: unknown, fallback: string) {
    const apiError = typeof err === 'object' && err !== null && 'error' in err
      ? (err as { error?: { error?: string; message?: string } }).error
      : null;
    this.error.set(apiError?.error ?? apiError?.message ?? fallback);
  }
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
