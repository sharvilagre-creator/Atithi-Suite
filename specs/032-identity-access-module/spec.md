# Feature Specification: Identity & Access Module

**Feature Branch**: `032-identity-access-module`  
**Created**: 2026-05-17  
**Status**: Draft  
**Input**: User description: "Plan and implement Identity & Access module in existing hotel booking system"

## User Scenarios & Testing

### User Story 1 - Staff/Admin Authentication (Priority: P1)

Hotel staff and administrators can sign in, sign out, refresh sessions, reset passwords, and retrieve their effective access context.

**Why this priority**: Every protected admin, staff, reporting, payment, and hotel operation depends on a trusted identity.

**Independent Test**: Sign in with a staff/admin account and verify `/api/v1/auth/me` returns user, roles, permissions, hotels, and menus.

**Acceptance Criteria**:

1. **Given** valid credentials, **When** the user signs in, **Then** the API returns an access token, sets/rotates a refresh cookie, records login activity, and returns role, permission, hotel, and menu context.
2. **Given** invalid credentials, **When** the user signs in repeatedly, **Then** failed login attempts are logged and lockout rules are applied.
3. **Given** an authenticated user, **When** the user logs out, **Then** the refresh token/session is revoked.

### User Story 2 - Role, Permission, Menu, and Hotel Access Management (Priority: P1)

Administrators can manage users, roles, permissions, role-permission mappings, menu permissions, and hotel access.

**Why this priority**: RBAC, fine-grained permissions, menu visibility, and hotel data boundaries are the core authorization model.

**Independent Test**: Grant a role `payment.refund`, remove it, and verify `/me` reflects the change after login/refresh.

**Acceptance Criteria**:

1. **Given** an admin user, **When** they assign roles/permissions/hotel access, **Then** changes are persisted through stored procedures and audit entries are recorded.
2. **Given** a staff user assigned to one hotel, **When** they request hotel-scoped APIs, **Then** backend hotel-access checks can allow assigned hotels and deny unassigned hotels.
3. **Given** a role menu mapping, **When** Angular loads identity context, **Then** the sidebar and permission directive use the returned menu/permission claims for UI visibility.

### User Story 3 - Customer OTP Identity (Priority: P2)

Customers can request and verify OTP login, receive a customer session, and access only their own bookings/payments/documents.

**Why this priority**: Customer self-service needs account access without granting admin privileges.

**Independent Test**: Request OTP, verify OTP, and confirm the returned identity has Customer role and customer-only access.

**Acceptance Criteria**:

1. **Given** a mobile/email identifier, **When** OTP is requested, **Then** only an OTP hash is stored and no plain OTP is logged.
2. **Given** a valid OTP, **When** it is verified, **Then** a customer account and linked user identity are created or reused.
3. **Given** a customer token, **When** customer booking APIs receive a booking ID, **Then** ownership checks remain backend-enforced.

### User Story 4 - Audit and Session Operations (Priority: P2)

Security administrators can review login activity, failed attempts, sessions, and permission changes.

**Why this priority**: Security-sensitive identity changes must be traceable.

**Independent Test**: Change role permissions and revoke a session, then verify the audit/login/session screens and APIs show the events.

**Acceptance Criteria**:

1. **Given** permission or hotel access changes, **When** the operation succeeds, **Then** an audit log records actor, action, target, timestamp, and safe before/after context.
2. **Given** an active session, **When** an admin revokes it, **Then** the session status changes and a security event is recorded.

### Edge Cases

- Locked, inactive, blocked, deleted, and pending users cannot sign in.
- Customers cannot receive staff hotel access.
- Super Admin can be treated as platform-wide for hotel/menu management, but backend checks must still execute.
- Only one primary hotel is allowed for a user.
- Refresh tokens, OTPs, MFA secrets, reset tokens, and passwords are never stored in plaintext.
- Frontend menu hiding is not security; API policies and ownership checks are authoritative.

## Requirements

### Functional Requirements

- **FR-001**: System MUST separate authentication from authorization and expose `/api/v1/auth/me`.
- **FR-002**: System MUST support staff/admin login, logout, refresh, password reset, and change password.
- **FR-003**: System MUST support users, roles, permissions, role permissions, user roles, hotel access, menus, menu permissions, customer accounts, OTP requests, sessions, login activity, MFA method records, and audit logs.
- **FR-004**: System MUST authorize protected APIs through roles, permission policies, hotel access, and customer ownership checks.
- **FR-005**: System MUST use stored procedures for identity/access insert, update, delete, and fetch operations wherever possible.
- **FR-006**: System MUST store password, OTP, reset token, and refresh token hashes instead of plaintext secret values.
- **FR-007**: System MUST seed company-standard roles, permissions, and MVP user/security menus.
- **FR-008**: System MUST provide a responsive Angular UI for Users, Roles, Permissions, Role Permissions, Menu Permissions, Hotel Access, Customer Accounts, Login Activity, and Sessions.
- **FR-009**: System MUST keep MFA optional for MVP while persisting MFA methods and allowing future policy enforcement for privileged roles/actions.
- **FR-010**: API changes MUST be visible in OpenAPI through controller metadata and response types.

### Operational Requirements

- **OR-001**: Database changes are delivered as an idempotent SQL migration script and executed in the local `AtithiSuite_V1` database.
- **OR-002**: Audit events are required for user, role, permission, menu access, hotel access, password reset, login/logout, session revoke, MFA, and OTP actions.
- **OR-003**: Rollback can disable new routes and leave additive tables/columns in place; destructive schema changes are avoided.

### Key Entities

- **Users**: Staff/admin/customer/API identity and lockout/status metadata.
- **Roles**: Broad responsibilities such as Super Admin, Owner, Hotel Admin, Manager, Front Desk, Accountant, Housekeeping, Maintenance, Customer.
- **Permissions**: Fine-grained action codes such as `booking.view`, `payment.refund`, and `hotel-access.manage`.
- **RolePermissions/UserRoles**: Effective authorization grants.
- **Menus/RoleMenuPermissions**: Angular menu visibility and UI action affordances.
- **HotelStaffAssignments**: Hotel access boundary for staff.
- **CustomerAccounts/CustomerOtpRequests**: Customer OTP identity and customer account linkage.
- **RefreshTokens/UserSessions/LoginActivityLogs/AuditLogs/UserMfaMethods/PasswordResetTokens**: Security and traceability records.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Authenticated staff can retrieve `/api/v1/auth/me` with roles, permissions, menus, and hotels in under 500 ms on local dev data.
- **SC-002**: Failed login attempts are visible in login activity immediately after failure.
- **SC-003**: Admin can update role permissions and menu permissions without direct table access.
- **SC-004**: Customer OTP requests store only OTP hashes and expire within the configured short window.

## Assumptions

- Existing `Users`, `Roles`, `UserRoles`, `RefreshTokens`, and `HotelStaffAssignments` are preserved and extended.
- Browser admin remains JWT plus HttpOnly refresh cookie in this repo; the design keeps cookie/BFF compatibility for a future deployment change.
- OTP delivery provider integration is outside this slice; the API stores/verifies OTP hashes and exposes delivery metadata.
- MFA enrollment/challenge enforcement is prepared in schema and policy, but full MFA UX is later scope.
