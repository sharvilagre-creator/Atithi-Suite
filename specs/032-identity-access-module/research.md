# Research: Identity & Access Module

## Decision: Extend Existing Identity Tables

**Rationale**: The live schema already contains `Users`, `Roles`, `UserRoles`, `RefreshTokens`, and `HotelStaffAssignments`. Extending these tables avoids destructive changes and keeps existing owner/admin/customer login working.

**Alternatives considered**: Replacing with ASP.NET Identity or recreating GUID-based roles. Both were rejected for this slice because they would require broad migration and route/claim compatibility work.

## Decision: Stored Procedure Identity Data Access

**Rationale**: User requested stored procedures for insert/update/delete/fetch wherever possible. Dapper stored procedure access matches existing repository patterns for reports, notification, booking, and customer API modules.

**Alternatives considered**: EF Core CRUD. EF remains for legacy mapping compatibility, but new identity operations use stored procedures.

## Decision: RBAC Plus Permission Claims

**Rationale**: Roles describe responsibilities; permission codes authorize exact actions such as `payment.refund` and `hotel-access.manage`. JWTs carry role and permission claims, while `/me` can refresh the full context.

**Alternatives considered**: Role-name-only authorization. Rejected because it cannot safely express refund, rate change, hotel access, or report restrictions.

## Decision: JWT Access Token Plus HttpOnly Refresh Cookie

**Rationale**: Existing frontend already sends bearer access tokens and stores refresh tokens in HttpOnly cookies. This supports browser usage now and mobile token usage later.

**Alternatives considered**: Full BFF/cookie-only conversion. Deferred because it is a deployment-style change beyond this module, but the schema/service design remains compatible.

## Decision: Customer OTP Creates/Links Customer User Identity

**Rationale**: Existing customer self-service APIs resolve ownership by current user ID and linked customer records. OTP login therefore creates or reuses a customer-role user identity linked through `CustomerAccounts` and customer/guest records.

**Alternatives considered**: Customer-account-only JWT subject. Rejected because existing APIs expect `ClaimTypes.NameIdentifier` to be a user ID.

## Decision: MFA Schema Now, Challenge UX Later

**Rationale**: MVP requires MFA later, not full enrollment now. `UserMfaMethods` and privileged-role metadata are added so MFA policy can be enforced in a follow-up without reshaping identity storage.

**Alternatives considered**: Blocking privileged login until MFA enrollment. Rejected for MVP because it would strand existing seeded admin/owner accounts.
