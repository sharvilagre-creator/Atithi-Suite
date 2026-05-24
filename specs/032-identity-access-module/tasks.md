# Tasks: Identity & Access Module

**Input**: Design documents from `specs/032-identity-access-module/`  
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/identity-access-api.md`, `quickstart.md`

**Tests**: Required. Backend identity/security changes need stored-procedure, authorization, service, and API tests. Angular changes need auth service, guard/directive, customer OTP, and admin UI tests where practical.

**Organization**: Tasks are grouped by user story so each story can be implemented and tested independently after the shared foundation is complete.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel because it touches different files and does not depend on incomplete same-story work.
- **[Story]**: Maps to user stories in `specs/032-identity-access-module/spec.md`.
- All task descriptions include exact file paths.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Establish the feature workspace and shared structure.

- [X] T001 Review Identity & Access design inputs in `specs/032-identity-access-module/spec.md`, `specs/032-identity-access-module/plan.md`, and `specs/032-identity-access-module/research.md`
- [X] T002 Update implementation guidance link for this feature in `.github/copilot-instructions.md`
- [X] T003 [P] Create API identity folders in `src/AtithiSuite.API/Auth/` and `src/AtithiSuite.API/Controllers/`
- [X] T004 [P] Create application identity folders in `src/AtithiSuite.Application/DTOs/IdentityAccess/` and `src/AtithiSuite.Application/Services/`
- [X] T005 [P] Create infrastructure identity folders in `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/` and `src/AtithiSuite.Infrastructure/Repositories/`
- [X] T006 [P] Create Angular identity folders in `frontend/src/app/features/identity-access/`, `frontend/src/app/core/directives/`, and `frontend/src/app/core/guards/`
- [X] T007 [P] Create backend identity test folder in `tests/AtithiSuite.API.Tests/IdentityAccess/`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core schema, stored-procedure, repository, auth-policy, and DI work required by every user story.

**CRITICAL**: No user story work should begin until this phase is complete.

- [X] T008 Define additive identity/access schema, indexes, TVPs, and seed data in `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/identity-access-module.sql`
- [X] T009 Add stored procedures for identity CRUD, role mappings, menu mappings, hotel access, OTP, refresh tokens, sessions, login activity, and audit in `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/identity-access-module.sql`
- [X] T010 Execute `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/identity-access-module.sql` against SQL Server database `AtithiSuite_V1`
- [X] T011 [P] Define identity repository contracts and records in `src/AtithiSuite.Core/Interfaces/IIdentityAccessRepository.cs`
- [X] T012 Implement Dapper stored-procedure repository in `src/AtithiSuite.Infrastructure/Repositories/IdentityAccessRepository.cs`
- [X] T013 Register identity repository and services in `src/AtithiSuite.Infrastructure/DependencyInjection.cs` and `src/AtithiSuite.API/Program.cs`
- [X] T014 [P] Update JWT claim generation for roles, role codes, permissions, user type, and customer account in `src/AtithiSuite.Application/Services/IJwtService.cs` and `src/AtithiSuite.Infrastructure/Auth/JwtService.cs`
- [X] T015 [P] Add dynamic permission and hotel-access authorization policy infrastructure in `src/AtithiSuite.API/Auth/PermissionAuthorization.cs`
- [X] T016 [P] Add stored-procedure contract tests in `tests/AtithiSuite.API.Tests/IdentityAccess/IdentityAccessSqlScriptTests.cs` and `tests/AtithiSuite.API.Tests/IdentityAccess/IdentityAccessRepositoryStoredProcedureTests.cs`

**Checkpoint**: Foundation ready. User stories can now proceed in priority order or in parallel where staffed.

---

## Phase 3: User Story 1 - Staff/Admin Authentication (Priority: P1)

**Goal**: Staff/admin users can log in, refresh, log out, reset/change passwords, and retrieve `/me` with roles, permissions, hotels, and menus.

**Independent Test**: Sign in with a staff/admin account and verify `GET /api/v1/auth/me` returns user, roles, permissions, hotels, and menus.

### Tests and Contracts for User Story 1

- [X] T017 [P] [US1] Add staff login and `/me` API contract details in `specs/032-identity-access-module/contracts/identity-access-api.md`
- [X] T018 [P] [US1] Add staff auth service tests for valid login, invalid login, lockout, refresh, logout, and reset password in `tests/AtithiSuite.API.Tests/IdentityAccess/StaffAuthServiceTests.cs`
- [X] T019 [P] [US1] Add staff auth endpoint tests for `/api/v1/auth/staff/login`, `/refresh`, `/logout`, `/forgot-password`, `/reset-password`, `/change-password`, and `/api/v1/auth/me` in `tests/AtithiSuite.API.Tests/IdentityAccess/StaffAuthEndpointsTests.cs`
- [X] T020 [P] [US1] Add Angular auth service and admin login tests in `frontend/src/app/core/auth/auth.service.spec.ts` and `frontend/src/app/features/auth/admin-login.component.spec.ts`

### Implementation for User Story 1

- [X] T021 [P] [US1] Expand auth request/response DTOs in `src/AtithiSuite.Application/DTOs/Auth/LoginRequest.cs` and `src/AtithiSuite.Application/DTOs/Auth/AuthResponse.cs`
- [X] T022 [US1] Implement staff login, refresh, logout, `/me`, password reset, and change password in `src/AtithiSuite.Application/Services/AuthService.cs`
- [X] T023 [US1] Implement staff auth endpoints in `src/AtithiSuite.API/Controllers/AuthV1Controller.cs`
- [X] T024 [US1] Update legacy auth compatibility endpoints in `src/AtithiSuite.API/Controllers/AuthController.cs`
- [X] T025 [US1] Map existing refresh token column names for EF compatibility in `src/AtithiSuite.Infrastructure/Data/AppDbContext.cs`
- [X] T026 [US1] Add login activity recording and lockout updates through `src/AtithiSuite.Infrastructure/Repositories/IdentityAccessRepository.cs`
- [X] T027 [US1] Update Angular auth state, refresh flow, role handling, and `/me` loading in `frontend/src/app/core/auth/auth.service.ts` and `frontend/src/app/core/models/auth.model.ts`
- [X] T028 [US1] Update HTTP auth and refresh interceptors for v1 staff auth routes in `frontend/src/app/core/auth/auth.interceptor.ts` and `frontend/src/app/core/http/refresh.interceptor.ts`
- [X] T029 [US1] Update admin login flow to use staff auth in `frontend/src/app/features/auth/admin-login.component.ts`
- [X] T030 [US1] Validate US1 via `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter IdentityAccess` and staff login smoke calls to `http://localhost:5011/api/v1/auth/staff/login`

**Checkpoint**: Staff/admin authentication is fully functional and independently testable.

---

## Phase 4: User Story 2 - Role, Permission, Menu, and Hotel Access Management (Priority: P1)

**Goal**: Administrators can manage users, roles, permissions, role mappings, menu access, and hotel access through stored-procedure-backed APIs and a responsive Angular UI.

**Independent Test**: Grant and remove `payment.refund` from a role, then verify `/api/v1/auth/me` reflects the permission change after login/refresh.

### Tests and Contracts for User Story 2

- [X] T031 [P] [US2] Add security administration endpoint contract details in `specs/032-identity-access-module/contracts/identity-access-api.md`
- [X] T032 [P] [US2] Add API tests for security users, roles, permissions, role permissions, role menus, and hotel access in `tests/AtithiSuite.API.Tests/IdentityAccess/SecurityControllerTests.cs`
- [X] T033 [P] [US2] Add authorization policy tests for `RequirePermissionAttribute` and `RequireHotelAccessAttribute` in `tests/AtithiSuite.API.Tests/IdentityAccess/PermissionAuthorizationTests.cs`
- [X] T034 [P] [US2] Add Angular identity admin service tests in `frontend/src/app/core/services/identity-access.service.spec.ts`
- [X] T035 [P] [US2] Add Angular permission guard/directive tests in `frontend/src/app/core/guards/permission.guard.spec.ts` and `frontend/src/app/core/directives/has-permission.directive.spec.ts`
- [X] T036 [P] [US2] Add Angular User & Security page interaction tests in `frontend/src/app/features/identity-access/identity-access-page.component.spec.ts`

### Implementation for User Story 2

- [X] T037 [P] [US2] Add security admin DTOs in `src/AtithiSuite.Application/DTOs/IdentityAccess/IdentityAccessDtos.cs`
- [X] T038 [US2] Implement user, role, permission, menu, and hotel access service operations in `src/AtithiSuite.Application/Services/IdentityAccessService.cs`
- [X] T039 [US2] Implement security administration endpoints in `src/AtithiSuite.API/Controllers/SecurityController.cs`
- [X] T040 [US2] Enforce permission policies on security administration endpoints in `src/AtithiSuite.API/Controllers/SecurityController.cs`
- [X] T041 [US2] Implement stored-procedure repository methods for user, role, permission, menu, and hotel access management in `src/AtithiSuite.Infrastructure/Repositories/IdentityAccessRepository.cs`
- [X] T042 [P] [US2] Add Angular identity access DTOs in `frontend/src/app/core/models/identity-access.model.ts`
- [X] T043 [US2] Add Angular identity access API service in `frontend/src/app/core/services/identity-access.service.ts`
- [X] T044 [US2] Add Angular permission guard and structural directive in `frontend/src/app/core/guards/permission.guard.ts` and `frontend/src/app/core/directives/has-permission.directive.ts`
- [X] T045 [US2] Add responsive User & Security workbench in `frontend/src/app/features/identity-access/identity-access-page.component.ts`
- [X] T046 [US2] Register User & Security route and admin menu entry in `frontend/src/app/app.routes.ts` and `frontend/src/app/shared/layouts/admin-layout/admin-layout.component.ts`
- [X] T047 [US2] Validate US2 by changing role permissions through `/api/v1/security/roles/{roleId}/permissions` and checking `/api/v1/auth/me`

**Checkpoint**: Admin authorization management is fully functional and independently testable.

---

## Phase 5: User Story 3 - Customer OTP Identity (Priority: P2)

**Goal**: Customers can request OTP login, verify OTP, receive a customer identity/session, and remain restricted to customer-owned resources.

**Independent Test**: Request OTP, verify OTP, and confirm the returned identity has Customer role and customer-only access.

### Tests and Contracts for User Story 3

- [X] T048 [P] [US3] Add customer OTP contract details in `specs/032-identity-access-module/contracts/identity-access-api.md`
- [X] T049 [P] [US3] Add customer OTP service tests for request, hash storage, expiry, attempt limit, account creation, refresh, and logout in `tests/AtithiSuite.API.Tests/IdentityAccess/CustomerOtpAuthServiceTests.cs`
- [X] T050 [P] [US3] Add customer OTP endpoint tests for `/api/v1/customer/auth/request-otp`, `/verify-otp`, `/refresh`, `/logout`, and `/api/v1/customer/me` in `tests/AtithiSuite.API.Tests/IdentityAccess/CustomerAuthEndpointsTests.cs`
- [X] T051 [P] [US3] Add Angular customer OTP login tests in `frontend/src/app/features/auth/login.component.spec.ts`

### Implementation for User Story 3

- [X] T052 [P] [US3] Add customer OTP request/verify DTOs in `src/AtithiSuite.Application/DTOs/IdentityAccess/IdentityAccessDtos.cs`
- [X] T053 [US3] Implement OTP hashing, verification, customer account creation, customer JWT, refresh, logout, and `/me` in `src/AtithiSuite.Application/Services/IdentityAccessService.cs`
- [X] T054 [US3] Implement customer auth endpoints in `src/AtithiSuite.API/Controllers/CustomerAuthController.cs`
- [X] T055 [US3] Implement customer OTP stored-procedure repository methods in `src/AtithiSuite.Infrastructure/Repositories/IdentityAccessRepository.cs`
- [X] T056 [US3] Add customer OTP auth models and methods in `frontend/src/app/core/models/auth.model.ts` and `frontend/src/app/core/auth/auth.service.ts`
- [X] T057 [US3] Convert customer login page to OTP request/verify flow in `frontend/src/app/features/auth/login.component.ts`
- [X] T058 [US3] Validate customer ownership still resolves through user claims in `src/AtithiSuite.Application/Services/CustomerIdentityScopeService.cs`

**Checkpoint**: Customer OTP identity is functional without granting admin/staff access.

---

## Phase 6: User Story 4 - Audit and Session Operations (Priority: P2)

**Goal**: Security administrators can review login activity, failed attempts, active sessions, permission changes, and revoke sessions.

**Independent Test**: Change role permissions and revoke a session, then verify audit/login/session APIs and UI tabs show the events.

### Tests and Contracts for User Story 4

- [X] T059 [P] [US4] Add audit and session contract details in `specs/032-identity-access-module/contracts/identity-access-api.md`
- [X] T060 [P] [US4] Add audit/session API tests for login activity, active sessions, session revoke, audit logs, and permission change log in `tests/AtithiSuite.API.Tests/IdentityAccess/SecurityAuditSessionTests.cs`
- [X] T061 [P] [US4] Add repository tests for login activity, user sessions, and audit stored procedures in `tests/AtithiSuite.API.Tests/IdentityAccess/IdentityAccessRepositoryStoredProcedureTests.cs`
- [X] T062 [P] [US4] Add Angular session/audit tab tests in `frontend/src/app/features/identity-access/identity-access-page.component.spec.ts`

### Implementation for User Story 4

- [X] T063 [US4] Implement login activity, active session, session revoke, audit log, and permission change log service operations in `src/AtithiSuite.Application/Services/IdentityAccessService.cs`
- [X] T064 [US4] Implement audit/session security endpoints in `src/AtithiSuite.API/Controllers/SecurityController.cs`
- [X] T065 [US4] Implement audit/session stored-procedure repository methods in `src/AtithiSuite.Infrastructure/Repositories/IdentityAccessRepository.cs`
- [X] T066 [US4] Add audit inserts to user, role, role-permission, menu-permission, hotel-access, password reset, logout, session revoke, and OTP operations in `src/AtithiSuite.Infrastructure/Persistence/Sql/IdentityAccess/identity-access-module.sql`
- [X] T067 [US4] Add Login Activity, Active Sessions, and Audit tabs to `frontend/src/app/features/identity-access/identity-access-page.component.ts`
- [X] T068 [US4] Validate US4 by revoking a session through `/api/v1/security/sessions/{sessionId}/revoke` and querying `/api/v1/security/audit-logs`

**Checkpoint**: Security operations are traceable and independently testable.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Finish quality, documentation, security hardening, and operational readiness across all stories.

- [X] T069 [P] Update quickstart verification steps in `specs/032-identity-access-module/quickstart.md`
- [X] T070 [P] Update data-model notes for any final schema/procedure naming in `specs/032-identity-access-module/data-model.md`
- [X] T071 [P] Update implementation plan verification notes in `specs/032-identity-access-module/plan.md`
- [X] T072 [P] Add or update OpenAPI coverage tests for identity endpoints in `tests/AtithiSuite.API.Tests/IdentityAccess/IdentityAccessOpenApiTests.cs`
- [X] T073 Run `dotnet build atithi-suite.slnx --no-restore` from repository root
- [X] T074 Run `dotnet test tests/AtithiSuite.API.Tests/AtithiSuite.API.Tests.csproj --filter IdentityAccess` from repository root
- [X] T075 Run `npm run build` from `frontend/`
- [X] T076 Execute smoke test for staff login and security list APIs against `http://localhost:5011/api/v1/auth/staff/login` and `http://localhost:5011/api/v1/security/users`
- [X] T077 Verify SQL deployment state with counts for `sp_IdentityAccess_%`, `dbo.Permissions`, and `dbo.Menus` in SQL Server database `AtithiSuite_V1`
- [X] T078 Review production security settings for refresh cookie, JWT issuer/audience, OTP/reset token exposure, and Data Protection key storage in `src/AtithiSuite.API/appsettings.json`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies.
- **Foundational (Phase 2)**: Depends on Setup and blocks all user stories.
- **US1 Staff/Admin Authentication (Phase 3)**: Depends on Foundation.
- **US2 Access Administration (Phase 4)**: Depends on Foundation and can run alongside US1 after shared auth DTOs/policies are stable.
- **US3 Customer OTP Identity (Phase 5)**: Depends on Foundation and customer auth DTO/repository primitives.
- **US4 Audit and Session Operations (Phase 6)**: Depends on Foundation; can run alongside US2/US3 after audit/session tables exist.
- **Polish (Phase 7)**: Depends on selected user stories being complete.

### User Story Dependencies

- **US1 (P1)**: Earliest MVP story after Foundation.
- **US2 (P1)**: Can begin after Foundation; depends on effective-context mechanics from US1 for full `/me` verification.
- **US3 (P2)**: Can begin after Foundation; independent of admin UI except shared auth token/session infrastructure.
- **US4 (P2)**: Can begin after Foundation; highest value after US1/US2 because it verifies security traceability.

### Within Each User Story

- Tests and contracts first.
- DTOs and repository contracts before services.
- Services before controllers.
- Backend authorization/audit before Angular consumption.
- Angular service before UI.
- Smoke validation after each story checkpoint.

---

## Parallel Execution Examples

### Setup

- T003, T004, T005, T006, and T007 can be done in parallel because they create separate folders.

### Foundation

- T011, T014, T015, and T016 can run in parallel after T008/T009 are drafted.
- T012 depends on T011 and stored-procedure names from T009.

### US1

- T017, T018, T019, and T020 can run in parallel.
- T021 and T027 can run in parallel because backend DTO files and Angular model files are separate.

### US2

- T031, T032, T033, T034, T035, and T036 can run in parallel.
- T037, T042, and T044 can run in parallel because they touch separate backend and frontend files.

### US3

- T048, T049, T050, and T051 can run in parallel.
- T052 and T056 can run in parallel before T053 and T057.

### US4

- T059, T060, T061, and T062 can run in parallel.
- T063, T064, T065, and T067 should be sequenced by service/API/repository/UI integration needs.

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 Setup.
2. Complete Phase 2 Foundation.
3. Complete US1 Staff/Admin Authentication.
4. Complete US2 Access Administration enough for users, roles, permissions, menu permissions, hotel access, and `/me`.
5. Validate with `quickstart.md`, backend IdentityAccess tests, Angular build, and API smoke tests.

### Incremental Delivery

1. Deliver US1 so the platform has a trusted identity and access context.
2. Deliver US2 so admins can manage RBAC, menu access, and hotel boundaries.
3. Deliver US3 so customer self-service can authenticate by OTP without admin privileges.
4. Deliver US4 so security teams can audit login, permission, and session events.
5. Polish, harden, and verify production configuration.

### Suggested MVP Scope

- US1 + US2 are the MVP for admin portal protection.
- US3 and US4 are next-priority increments for customer website/mobile readiness and operational security.

---

## Notes

- Stored procedures are mandatory for identity/access data operations wherever possible.
- No plaintext passwords, OTPs, reset tokens, refresh tokens, or MFA secrets should be stored or logged.
- Angular menu hiding is only a UX feature; backend permission, hotel-access, and ownership checks are authoritative.
- Existing `Roles.RoleId int` is preserved for compatibility with current data and code.
