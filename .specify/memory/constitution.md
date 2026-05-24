<!--
  SYNC IMPACT REPORT
  ==================
  Version Change: 1.1.0 -> 2.0.0
  Modified Principles:
    - I. Clean Architecture -> I. Enterprise Clean Architecture
    - II. Hybrid Data Access (EF Core + Dapper) -> II. API-First Modular Monolith
    - III. Security-First -> III. Identity, Authorization & Secrets
    - IV. Observability & Resilience -> IV. Auditability, Observability & Operations
    - V. Role-Based Authorization & Ownership -> V. Backend-Owned Business Rules
    - VI. Angular Frontend Architecture -> VI. Client Architecture
    - VII. Booking Domain Integrity & API Boundaries -> VII. Booking Integrity & Inventory
  Added Sections:
    - VIII. Quality Gates & Delivery Discipline
    - Enterprise Technology Rules
  Removed Sections:
    - EF Core/Dapper operation split as a constitutional mandate
    - Vue-era and earlier Angular-specific implementation details that do not belong in enterprise governance
  Templates:
    - .specify/templates/plan-template.md  updated - Constitution Check reflects v2 gates
    - .specify/templates/spec-template.md  updated - acceptance criteria and operational requirements explicit
    - .specify/templates/tasks-template.md updated - mandatory tests/OpenAPI/CI tasks reflected
    - .specify/templates/commands/*.md     not present
  Deferred TODOs: None. All placeholders resolved.
-->

# Atithi Suite Constitution

## Core Principles

### I. Enterprise Clean Architecture

The backend MUST use ASP.NET Core Web API on .NET 10 with C#. The solution MUST follow Clean
Architecture with these logical layers:

- **Domain**: enterprise hotel booking entities, value objects, domain services, and domain events.
  The Domain layer MUST NOT reference framework, persistence, transport, or UI concerns.
- **Application**: use cases, commands, queries, validation, authorization decisions, orchestration,
  and interfaces required by the application core.
- **Contracts**: request/response DTOs, API contracts, integration messages, and shared contract
  types that are safe to expose across clients and service boundaries.
- **Infrastructure**: persistence, identity provider integration, payment provider integration,
  messaging, files, logging sinks, and external systems.
- **API**: controllers/endpoints, authentication middleware, OpenAPI configuration, filters,
  health checks, and composition root.

Business data crossing API boundaries MUST use Contracts DTOs. Domain entities MUST NOT be exposed
directly from API endpoints or Angular/mobile clients.

**Rationale**: Enterprise booking systems need a stable domain core, versionable contracts, and
clear boundaries so web, mobile, operations, and integrations can evolve without leaking concerns
across layers.

### II. API-First Modular Monolith

The system MUST be API-first. Every API feature MUST be documented in OpenAPI before merge, including
request/response schemas, authorization requirements, error responses, and versioning impact.

The mobile app will be developed later and MUST consume the same public/authenticated API surface
as Angular unless a future spec documents a platform constraint that makes a shared API impractical.
Mobile-specific APIs are PROHIBITED by default.

The backend MUST start as a modular monolith. Modules SHOULD align to hotel, room inventory,
booking, pricing, cancellation, payment, identity, staff operations, and administration boundaries.
Microservices MUST NOT be introduced unless a future spec explicitly justifies the split with
operational evidence, independent deployment needs, scaling pressure, security/regulatory isolation,
and the simpler modular-monolith alternative that was rejected.

**Rationale**: API-first design keeps the platform mobile-ready from day one, while a modular
monolith avoids premature distributed-system cost.

### III. Identity, Authorization & Secrets

Authentication and authorization MUST be OAuth2/OpenID Connect-compatible. The design MUST support
external identity providers and standards-based access tokens without coupling clients to a custom
authentication scheme.

API authorization MUST support these roles at minimum:

- **Customer**: searches, books, pays, cancels when policy allows, and manages own profile/bookings.
- **Staff**: performs operational hotel tasks within assigned property scope.
- **Manager**: manages hotel operations, inventory, pricing, staff, and reports within assigned
  property or tenant scope.
- **Admin**: manages platform-wide configuration, tenants/properties, roles, and privileged actions.

Authorization MUST be enforced by backend policies and ownership/scope checks. Angular and mobile
guards are user-experience aids only and MUST NOT be treated as security boundaries.

Sensitive tokens, secrets, signing keys, client secrets, API keys, and connection strings MUST NOT
be stored in frontend code, mobile code, source-controlled settings, or JavaScript-readable browser
storage. Browser clients MUST store access tokens only in memory or use a secure backend-mediated
flow; refresh/session tokens MUST be HttpOnly and protected according to environment risk.

**Rationale**: Enterprise customers require standards-compatible identity, role separation, and
strict secret handling across web and future mobile clients.

### IV. Auditability, Observability & Operations

Audit logs are REQUIRED for booking, pricing, room inventory, payment, and user permission changes.
Audit entries MUST include actor, action, target, timestamp, correlation ID, and before/after values
when safe and relevant. Audit logs MUST NOT expose secrets, full payment credentials, or sensitive
personal data beyond the minimum required for compliance.

The platform MUST use centralized structured logging, correlation IDs, health checks, and
environment-based configuration. Production features MUST include monitoring and rollback
considerations before release.

Deployment structure MUST be Docker-ready. Configuration MUST come from environment-specific
sources and secret stores; code changes MUST NOT be required to move between local, test, staging,
and production environments.

**Rationale**: Hotel operations and payments need traceability, diagnosability, and recoverability
when something goes wrong.

### V. Backend-Owned Business Rules

Booking, pricing, cancellation, payment, room inventory, and availability rules MUST live in the
backend. Angular and mobile clients MUST NOT contain authoritative business rules for these areas.

Clients MAY perform formatting, optimistic UI hints, and non-authoritative validation for usability,
but the backend MUST recalculate and enforce final pricing, taxes, discounts, cancellation outcomes,
availability, inventory mutations, payment state, and booking status.

**Rationale**: Client-side business rules are easy to bypass and drift across web/mobile versions.
Backend ownership preserves correctness, consistency, and auditability.

### VI. Client Architecture

The web frontend MUST use Angular. Angular features MUST be structured around typed services,
components, route guards, validation, and centralized error handling. All Angular API traffic MUST
go through Angular services and configured HTTP interceptors.

Angular MUST consume the OpenAPI-documented API contracts and MUST NOT depend on backend internal
entities or database-shaped payloads. Any client-side validation MUST mirror contract constraints
for usability only; backend validation remains authoritative.

The future mobile app MUST consume the same API and authorization model as Angular. Any API change
for Angular MUST be reviewed for mobile compatibility unless the feature is explicitly web-only.

**Rationale**: Consistent client architecture keeps Angular maintainable now and prevents costly API
redesign when mobile development begins.

### VII. Booking Integrity & Inventory

Hotel room availability MUST be modeled as date-wise inventory. A simple room count without
per-date inventory records is PROHIBITED.

Booking confirmation MUST use database transactions and concurrency protection that prevents
double booking under simultaneous requests. The selected mechanism, such as SERIALIZABLE isolation,
row/version locks, optimistic concurrency tokens with retry, or a stored procedure, MUST be
documented and covered by integration tests.

Inventory changes caused by booking, cancellation, manual blocks, room maintenance, pricing plans,
and payment failure recovery MUST be traceable and auditable.

**Rationale**: Availability correctness is the heart of a booking system. Date-wise inventory and
transactional confirmation are non-negotiable for customer trust.

### VIII. Quality Gates & Delivery Discipline

Every feature MUST include acceptance criteria. Every backend feature MUST include unit and
integration tests. Every API feature MUST update OpenAPI contracts. Every Angular feature MUST
include service, UI, validation, and error-handling tests where applicable.

CI MUST run build, tests, formatting, and security checks before merge. Failing CI blocks merge
unless a documented emergency exception is approved by the project owner and followed by a tracked
remediation task.

Database changes MUST use migrations. Production-facing features MUST document monitoring signals,
rollback strategy, and any data migration recovery steps.

**Rationale**: Enterprise delivery needs repeatable quality checks, contract discipline, and
operational readiness rather than informal validation.

## Enterprise Technology Rules

| Concern | Rule |
|---------|------|
| Backend | ASP.NET Core Web API, .NET 10, C# |
| Frontend | Angular |
| Mobile | Later mobile app consumes the same API |
| Architecture | Clean Architecture: Domain, Application, Contracts, Infrastructure, API |
| Delivery style | API-first, OpenAPI documented, mobile-ready |
| System shape | Modular monolith first; microservices only with future spec justification |
| Data evolution | Database migrations required |
| Configuration | Environment-based configuration and externalized secrets |
| Operations | Centralized logging, health checks, Docker-ready deployment |
| Production readiness | Monitoring and rollback consideration required |

## Governance

- This constitution supersedes all other development guidelines for the Atithi Suite platform.
- Amendments require: (1) identifying the principle being changed, (2) bumping the version per
  SemVer rules below, (3) updating this file, and (4) propagating changes to dependent templates.
- Version bumping rules:
  - **MAJOR**: Removal or backward-incompatible redefinition of a principle.
  - **MINOR**: New principle or section added without redefining existing governance.
  - **PATCH**: Clarification, wording fix, or non-semantic refinement.
- Compliance review: All PRs MUST verify adherence to API-first contracts, backend-owned business
  rules, booking concurrency, security/authorization, audit logging, required tests, CI gates, and
  operational readiness before merge.
- All agent-generated plans, specs, and tasks MUST include a "Constitution Check" gate validating
  these principles before implementation begins.

**Version**: 2.0.0 | **Ratified**: 2026-04-26 | **Last Amended**: 2026-05-01
