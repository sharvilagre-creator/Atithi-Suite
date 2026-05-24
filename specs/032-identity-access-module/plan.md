# Implementation Plan: Identity & Access Module

**Branch**: `032-identity-access-module` | **Date**: 2026-05-17 | **Spec**: `specs/032-identity-access-module/spec.md`  
**Input**: Feature specification from `/specs/032-identity-access-module/spec.md`

## Summary

Implement an identity and access module for Atithi Suite by extending existing identity tables, adding security tables and stored procedures, wiring ASP.NET Core JWT/cookie-refresh authentication, dynamic permission policies, hotel-access checks, customer OTP login, audit/session tracking, and a responsive Angular administration UI.

## Technical Context

**Language/Version**: C# on .NET 10; Angular 21 with TypeScript 5.9  
**Primary Dependencies**: ASP.NET Core Web API, EF Core for legacy mappings, Dapper for stored procedure data access, BCrypt.Net, JWT bearer auth, Angular standalone components/forms/http  
**Storage**: SQL Server `AtithiSuite_V1` with idempotent SQL migration and stored procedures  
**Testing**: xUnit backend tests; Angular/Jest tests where touched; build verification with `dotnet test` and Angular build  
**Target Platform**: Local Windows dev SQL Server, production-ready ASP.NET Core API and Angular browser app  
**Project Type**: Web application with API and frontend  
**Performance Goals**: `/api/v1/auth/me` and admin security lists should run with indexed lookups and page sizes; login uses bounded lookup/update stored procedures  
**Constraints**: Preserve existing dirty worktree and existing `int` role IDs; avoid destructive schema changes; no plaintext passwords/OTPs/tokens; stored procedure data operations  
**Scale/Scope**: MVP identity/access foundation for admin portal, customer web, mobile-token readiness, and future MFA/SSO

## Constitution Check

- Technology: PASS. Backend remains ASP.NET Core Web API on .NET 10/C#; frontend remains Angular.
- Architecture: PASS. API controllers call Application services; Infrastructure owns Dapper/stored procedures; DTOs are not database entities.
- API-first: PASS. New controllers expose documented routes and response metadata through Swagger.
- System shape: PASS. Modular monolith; no microservices.
- Business rules: PASS. Identity, hotel access, permission checks, and customer ownership remain backend-owned.
- Booking integrity: PASS. No booking inventory model changes.
- Identity/security: PASS. Permission policies, hotel access requirement, token hashing, OTP hashing, lockout, and audit/session tables are introduced.
- Auditability: PASS. Permission, user, role, hotel access, session, login, password, and OTP events are auditable.
- Quality: PASS. Adds stored-procedure tests and build/test verification.
- Operations: PASS. Idempotent SQL script is executable locally; rollback is additive/disable-routes.

## Project Structure

```text
src/
├── AtithiSuite.API/
│   ├── Auth/
│   └── Controllers/
├── AtithiSuite.Application/
│   ├── DTOs/Auth/
│   ├── DTOs/IdentityAccess/
│   └── Services/
├── AtithiSuite.Core/
│   └── Interfaces/
└── AtithiSuite.Infrastructure/
    ├── Auth/
    ├── Persistence/Sql/IdentityAccess/
    └── Repositories/

frontend/
└── src/app/
    ├── core/auth/
    ├── core/guards/
    ├── core/services/
    ├── core/directives/
    └── features/identity-access/

tests/
└── AtithiSuite.API.Tests/
    └── IdentityAccess/
```

**Structure Decision**: Use existing API/Application/Core/Infrastructure/Angular layout. Identity data access uses Dapper stored procedures to satisfy consistency, security, and performance requirements.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Preserve `Roles.RoleId int` instead of replacing with GUID | Existing code and data use `int` role IDs | Replacing role PKs would break current auth, seed data, FKs, and UI unexpectedly |
