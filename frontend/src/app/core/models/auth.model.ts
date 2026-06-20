export interface AuthState {
  userId: string;
  firstName?: string;
  lastName?: string | null;
  fullName?: string;
  email?: string;
  name: string;
  role: string;
  roles: string[];
  roleCodes: string[];
  userType: string;
  permissions: string[];
  hotels: UserHotel[];
  menus: UserMenu[];
  selectedHotelId?: string;
  selectedHotelName?: string;
  accessToken: string;
  accessTokenExpiresAt?: number | null;
}

export interface LoginRequest {
  email: string;
  password: string;
  deviceId?: string;
  deviceName?: string;
}

export interface StaffMfaVerifyRequest {
  mfaChallengeId: string;
  code: string;
  deviceId?: string;
  deviceName?: string;
}

export interface StaffPasswordResetRequest {
  identifier: string;
}

export interface StaffPasswordResetResponse {
  passwordResetTokenId?: string | null;
  expiresOnUtc?: string | null;
  deliveryStatus: string;
  developmentResetToken?: string | null;
}

export interface RegisterRequest {
  firstName?: string;
  lastName?: string;
  name?: string;
  email: string;
  password: string;
  role: 'Customer' | 'Owner';
}

export interface AuthResponse {
  accessToken: string;
  refreshTokenExpiresOnUtc?: string | null;
  mfaRequired?: boolean;
  mfaChallengeId?: string | null;
  mfaExpiresOnUtc?: string | null;
  developmentMfaCode?: string | null;
  user: AuthUser;
}

export interface RefreshTokenResponse {
  accessToken: string;
  refreshTokenExpiresOnUtc?: string | null;
  user?: AuthUser;
}

export interface AuthUser {
  userId: string;
  firstName?: string;
  lastName?: string | null;
  fullName?: string;
  email?: string;
  mobileNumber?: string | null;
  userType?: string;
  roles?: string[];
  roleCodes?: string[];
  permissions?: string[];
  hotels?: UserHotel[];
  menus?: UserMenu[];
}

export interface UserHotel {
  hotelId: string;
  hotelName: string;
  isPrimaryHotel: boolean;
  canAccessHotel: boolean;
  departmentId?: string | null;
  departmentName?: string | null;
  employeeId?: string | null;
  designation?: string | null;
}

export interface UserMenu {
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
  children?: UserMenu[];
}

export interface MeResponse {
  user: AuthUser;
  roles?: string[];
  permissions?: string[];
  hotels?: UserHotel[];
  menus?: UserMenu[];
}

export interface CustomerOtpRequest {
  mobileNumber?: string;
  email?: string;
  purpose: 'Login' | 'BookingLookup' | 'Payment' | 'Cancellation';
}

export interface CustomerOtpResponse {
  otpRequestId: string;
  expiresOnUtc: string;
  deliveryStatus: string;
  developmentOtp?: string | null;
}

export interface CustomerOtpVerifyRequest {
  otpRequestId: string;
  otp: string;
  deviceId?: string;
  deviceName?: string;
}
