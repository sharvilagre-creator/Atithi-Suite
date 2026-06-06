export interface PagedResponse<T> {
  items: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}

export interface SecurityListQuery {
  search?: string;
  status?: string;
  action?: string;
  fromDate?: string;
  toDate?: string;
  pageNumber?: number;
  pageSize?: number;
}

export interface SecurityUserListQuery extends SecurityListQuery {
  userType?: string;
  excludeUserType?: string;
}

export interface SecurityUser {
  userId: string;
  fullName: string;
  userName?: string | null;
  email: string;
  mobileNumber?: string | null;
  userType: string;
  status: string;
  lastLoginOnUtc?: string | null;
  isMfaEnabled?: boolean;
  accessFailedCount?: number;
  passwordChangedOnUtc?: string | null;
  createdOnUtc?: string | null;
  lastActivityOnUtc?: string | null;
  lockoutEndUtc?: string | null;
  roles?: string | null;
  primaryHotel?: string | null;
  department?: string | null;
  highestRoleRank?: number;
}

export interface SecurityUserSaveRequest {
  fullName: string;
  userType: string;
  userName: string;
  email: string;
  mobileNumber?: string | null;
  password?: string | null;
  isMfaEnabled: boolean;
  status: string;
  roleIds: number[];
}

export interface SecurityRole {
  roleId: number;
  roleCode: string;
  roleName: string;
  description?: string | null;
  isSystemRole: boolean;
  status: string;
  securityRank: number;
  userCount: number;
  permissionCount: number;
}

export interface SecurityRoleSaveRequest {
  roleCode: string;
  roleName: string;
  description?: string | null;
  isSystemRole: boolean;
  status: string;
  securityRank?: number | null;
}

export interface Permission {
  permissionId: string;
  permissionCode: string;
  permissionName: string;
  moduleName: string;
  description?: string | null;
  displayOrder: number;
  status: string;
  canAccess: boolean;
}

export interface RolePermissionSaveRequest {
  permissions: Array<{
    permissionId: string;
    canAccess: boolean;
  }>;
}

export interface MenuPermission {
  menuId: string;
  parentMenuId?: string | null;
  menuCode: string;
  menuName: string;
  routePath?: string | null;
  icon?: string | null;
  moduleName?: string | null;
  displayOrder: number;
  canView: boolean;
  canAdd: boolean;
  canEdit: boolean;
  canDelete: boolean;
  canApprove: boolean;
  canExport: boolean;
  children: MenuPermission[];
}

export type MenuPermissionFlag = 'canView' | 'canAdd' | 'canEdit' | 'canDelete' | 'canApprove' | 'canExport';

export interface RoleMenuPermissionSaveRequest {
  menus: Array<Pick<MenuPermission, 'menuId' | MenuPermissionFlag>>;
}

export interface HotelAccess {
  hotelId: string;
  hotelName: string;
  assignmentId?: string | null;
  employeeId?: string | null;
  departmentId?: string | null;
  departmentName?: string | null;
  designation?: string | null;
  canAccessHotel: boolean;
  isPrimaryHotel: boolean;
  status?: string | null;
}

export interface HotelAccessSaveRequest {
  hotels: Array<{
    hotelId: string;
    employeeId?: string | null;
    departmentId?: string | null;
    designation?: string | null;
    canAccessHotel: boolean;
    isPrimaryHotel: boolean;
  }>;
}

export interface CustomerAccount {
  customerAccountId: string;
  userId?: string | null;
  customerId?: string | null;
  guestId?: string | null;
  fullName?: string | null;
  userName?: string | null;
  userType?: string | null;
  userEmail?: string | null;
  userMobileNumber?: string | null;
  hasLinkedUser?: boolean;
  mobileNumber?: string | null;
  email?: string | null;
  isMobileVerified: boolean;
  isEmailVerified: boolean;
  userStatus?: string | null;
  status: string;
  lastLoginOnUtc?: string | null;
  isMfaEnabled?: boolean;
  accessFailedCount?: number;
  passwordChangedOnUtc?: string | null;
  lastActivityOnUtc?: string | null;
  lockoutEndUtc?: string | null;
  roles?: string | null;
  createdOnUtc: string;
}

export interface LoginActivity {
  id: string;
  userId?: string | null;
  fullName?: string | null;
  customerAccountId?: string | null;
  loginType: string;
  loginIdentifier?: string | null;
  ipAddress?: string | null;
  userAgent?: string | null;
  deviceId?: string | null;
  loginStatus: string;
  failureReason?: string | null;
  createdOnUtc: string;
}

export interface UserSession {
  sessionId: string;
  userId?: string | null;
  fullName?: string | null;
  customerAccountId?: string | null;
  sessionType: string;
  ipAddress?: string | null;
  userAgent?: string | null;
  deviceId?: string | null;
  startedOnUtc: string;
  lastActivityOnUtc?: string | null;
  expiresOnUtc?: string | null;
  revokedOnUtc?: string | null;
  revokeReason?: string | null;
  status: string;
}

export interface AuditLog {
  auditLogId: string;
  actorUserId?: string | null;
  actorName?: string | null;
  action: string;
  entityName: string;
  entityId?: string | null;
  hotelId?: string | null;
  hotelName?: string | null;
  correlationId?: string | null;
  ipAddress?: string | null;
  userAgent?: string | null;
  beforeValue?: string | null;
  afterValue?: string | null;
  createdOnUtc: string;
}
