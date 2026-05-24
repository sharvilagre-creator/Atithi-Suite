# Data Model: Identity & Access Module

## Existing Extended Tables

### Users

Existing login table extended with `UserType`, normalized username/email, full name, mobile confirmation, MFA flag, lockout fields, status, soft-delete columns, and audit timestamps.

Relationships:
- Many-to-many Roles through UserRoles.
- One-to-many HotelStaffAssignments for staff hotel access.
- One-to-many RefreshTokens and UserSessions.

Validation:
- Status: `Active`, `Inactive`, `Locked`, `Pending`, `Blocked`.
- UserType: `SuperAdmin`, `Owner`, `HotelAdmin`, `Manager`, `Staff`, `Customer`, `ApiClient`.
- PasswordHash stores adaptive hash only.

### Roles

Existing role table extended with `RoleCode`, description, status, system-role flag, and audit columns.

Validation:
- RoleCode unique while active.
- Status: `Active`, `Inactive`.

### UserRoles

Existing mapping extended with assignment metadata and status.

Validation:
- Active user-role mapping is unique.

### RefreshTokens

Existing table extended with token hash, customer account, device, IP, user agent, and replacement hash metadata.

Validation:
- Store hash only for new tokens.
- Rotate on refresh and revoke on logout/password reset.

### HotelStaffAssignments

Used as hotel access mapping with `CanAccessHotel`, `IsPrimaryHotel`, department, designation, and status.

Validation:
- Customer users must not receive staff hotel access.
- One primary hotel per user.

## New Tables

### Permissions

Fields: PermissionId, PermissionCode, PermissionName, ModuleName, Description, DisplayOrder, Status, CreatedOnUtc.

### RolePermissions

Fields: Id, RoleId, PermissionId, CanAccess, CreatedBy, CreatedOnUtc.

### Menus

Fields: MenuId, ParentMenuId, MenuCode, MenuName, RoutePath, Icon, ModuleName, DisplayOrder, IsVisible, Status.

### RoleMenuPermissions

Fields: Id, RoleId, MenuId, CanView, CanAdd, CanEdit, CanDelete, CanApprove, CanExport, CreatedBy, CreatedOnUtc.

### CustomerAccounts

Fields: CustomerAccountId, UserId, CustomerId, GuestId, MobileNumber, Email, verification flags, Status, LastLoginOnUtc, CreatedOnUtc, ModifiedOnUtc.

### CustomerOtpRequests

Fields: Id, MobileNumber, Email, OtpHash, Purpose, ExpiresOnUtc, VerifiedOnUtc, AttemptCount, IsUsed, CreatedOnUtc.

### UserSessions

Fields: SessionId, UserId, CustomerAccountId, SessionType, IP, user agent, device, started/last activity/expiry/revocation/status.

### LoginActivityLogs

Fields: Id, UserId, CustomerAccountId, LoginType, LoginIdentifier, IP, user agent, device, status, failure reason, CreatedOnUtc.

### PasswordResetTokens

Fields: Id, UserId, TokenHash, ExpiresOnUtc, UsedOnUtc, CreatedOnUtc, CreatedBy, IpAddress, UserAgent.

### UserMfaMethods

Fields: Id, UserId, MethodType, SecretReference, PhoneNumber, Email, default/verified flags, Status, CreatedOnUtc.

### AuditLogs

Fields: AuditLogId, ActorUserId, ActorCustomerAccountId, Action, EntityName, EntityId, HotelId, CorrelationId, IpAddress, UserAgent, BeforeValue, AfterValue, CreatedOnUtc.

## State Transitions

- User: Pending -> Active -> Locked/Blocked/Inactive; Locked -> Active after unlock.
- Refresh token: Active -> Revoked; Active -> Revoked + replacement on rotation.
- OTP: Requested -> Verified/Used or Expired.
- Session: Active -> Expired or Revoked.
