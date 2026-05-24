# Phase 0: Research — Angular 21 Frontend Migration

**Plan**: [plan.md](plan.md) | **Date**: 2026-05-01

---

## Research Questions

The following unknowns were identified from the Technical Context and resolved before Phase 1 design.

---

### RQ-001: Angular 21 Feature Availability

**Question**: Which Angular 17+ features are stable and recommended for production use in Angular 21?

**Decision**: Angular 21 inherits all stable features from Angular 17–20 and introduces further
signal-based primitives and performance improvements. All features referenced in FR-021–FR-031
are stable:

| Feature | Stable Since | Status in Angular 21 |
|---------|-------------|----------------------|
| Standalone components | Angular 14 | ✅ Default; `NgModule` no longer recommended |
| `signal()`, `computed()`, `effect()` | Angular 17 (stable) | ✅ Production-ready; `model()` and `input()` signal-based added in 17.1 |
| `@if`, `@for`, `@switch`, `@empty` control flow | Angular 17 | ✅ Stable; replaces `*ngIf`/`*ngFor` structural directives |
| `@defer` with `on viewport`, `on interaction`, `on idle` | Angular 17 | ✅ Stable; first-class deferred loading primitive |
| `inject()` function | Angular 14 | ✅ Preferred over constructor injection in standalone context |
| `provideHttpClient(withInterceptors([...]))` functional interceptors | Angular 15 | ✅ Stable; class-based `HTTP_INTERCEPTORS` token is legacy |
| Functional route guards (`CanActivateFn`) | Angular 14.2 | ✅ Preferred; class-based guards deprecated |
| `provideRouter()` + `withViewTransitions()` | Angular 17 | ✅ Stable; uses browser View Transitions API |
| `withComponentInputBinding()` | Angular 16 | ✅ Binds route params to `@Input()` / `input()` signals |
| esbuild builder (`@angular/build`) | Angular 17 (default) | ✅ Default builder; significantly faster than Webpack |

**Rationale**: Angular 21 is the evolution of the Angular 17 API surface. All listed features
are production-stable and recommended by the Angular team.

**Alternatives Considered**: Angular 16 — lacks stable Signals and new control-flow; not suitable.

---

### RQ-002: Tailwind CSS Integration with Angular CLI

**Question**: How is Tailwind CSS configured in an Angular CLI project without Vite?

**Decision**: Tailwind CSS integrates with Angular CLI via the PostCSS pipeline in the esbuild
builder. Configuration steps:

1. `npm install -D tailwindcss postcss autoprefixer`
2. `npx tailwindcss init` — generates `tailwind.config.js`
3. Set `content` in `tailwind.config.js` to `['./src/**/*.{html,ts}']`
4. Add Tailwind directives to `src/styles.css`:
   ```css
   @tailwind base;
   @tailwind components;
   @tailwind utilities;
   ```
5. Reference `styles.css` in `angular.json` under `projects.<app>.architect.build.options.styles`

Angular's esbuild builder invokes PostCSS automatically when a `postcss.config.js` is present.
No `vite.config.js` is needed.

**Rationale**: Official Angular + Tailwind CSS integration; zero custom build wiring; identical
output to Vite/PostCSS approach.

**Alternatives Considered**: Angular Material theming only — loses utility-first classes; Sass +
manual classes — higher maintenance.

---

### RQ-003: Token Refresh with Angular HttpClient Interceptors

**Question**: How to implement silent 401 → refresh → retry without circular loops in Angular
functional interceptors?

**Decision**: Two separate interceptors in the `withInterceptors([])` pipeline:

**`auth.interceptor.ts`** — Runs first; attaches the Bearer token from `AuthService.currentUser()` signal.
Skips requests to `/api/auth/refresh` and `/api/auth/login` to avoid sending a stale/expired
token on those calls.

**`refresh.interceptor.ts`** — Runs second; catches `HttpErrorResponse` with `status === 401`.
Uses a `BehaviorSubject<boolean>` `isRefreshing$` to serialise concurrent 401s. On the first 401:
1. Sets `isRefreshing$ = true`
2. Calls `AuthService.refresh()` (POST `/api/auth/refresh`)
3. On success: updates `currentUser` signal with new access token, repletes `isRefreshing$`,
   retries original request via `switchMap`
4. On failure: clears auth state, redirects to `/auth/login`
5. Concurrent 401s during refresh: filtered through `isRefreshing$.pipe(filter(v => !v), take(1))`
   then retried once refresh completes

This prevents the circular loop because `auth.interceptor` skips `/api/auth/refresh`, so the
refresh call never gets a stale Bearer header and never triggers another 401 → refresh cycle.

**Rationale**: Industry-standard pattern for silent token refresh; avoids multiple simultaneous
refresh calls; preserves the original request queue.

**Alternatives Considered**: Single interceptor — difficult to exclude `/auth/refresh` cleanly;
manual per-service 401 handling — inconsistent, error-prone.

---

### RQ-004: Angular Signals as Pinia Replacement

**Question**: Can Angular Signals fully replace Pinia's reactive store pattern for this app's
needs (auth state, search state, booking draft)?

**Decision**: Yes, for this scale. The mapping is:

| Pinia concept | Angular Signal equivalent |
|--------------|--------------------------|
| `ref()` / `reactive()` | `signal()` |
| `computed()` | `computed()` |
| `watch()` | `effect()` |
| Store actions | Methods on an `@Injectable({ providedIn: 'root' })` service |
| State persistence | `effect()` writing to sessionStorage for non-sensitive data |

For this application three signal-based services cover all state:
- `AuthService` — auth state signal + login/logout/refresh actions
- `HotelSearchService` — current search query signal + results signal
- `BookingDraftService` — selected room + dates signal passed to booking page

No NgRx, Akita, or third-party state library is needed.

**Rationale**: Angular Signals are sufficient for the state complexity of this app; avoids
additional dependencies and bundle weight.

**Alternatives Considered**: NgRx — well-suited for larger apps with complex async flows; overkill
here; adds ~50 KB gzipped; NGXS — similar overkill argument.

---

### RQ-005: `@defer` Trigger Strategy for Hotel Details Page

**Question**: Which `@defer` trigger(s) should be used for deferred sections (reviews, gallery,
amenity list)?

**Decision**:

| Section | Trigger | Rationale |
|---------|---------|-----------|
| Hotel reviews list | `@defer (on viewport)` | Reviews are below the fold; load only when user scrolls to them |
| Amenity grid | `@defer (on idle)` | Amenities are above the fold but non-blocking; load in idle time |
| Image gallery modal | `@defer (on interaction)` | Gallery loads only when user clicks a photo thumbnail |

Each `@defer` block includes a `@placeholder` (skeleton card) and `@error` (retry link).

**Rationale**: Aligns with FR-024; reduces initial parse/render work for the hotel details page,
which is the most content-heavy screen.

**Alternatives Considered**: `@defer (on immediate)` — equivalent to eager loading; defeats
purpose. Single `on viewport` for all — amenity list would flash too late.

---

### RQ-006: Jest Setup for Angular 21

**Question**: How to configure Jest with Angular 21 (standalone, esbuild)?

**Decision**: Use `jest-preset-angular` v14+ which supports Angular 17+ standalone components
and the esbuild compiler.

```jsonc
// jest.config.js
module.exports = {
  preset: 'jest-preset-angular',
  setupFilesAfterFramework: ['<rootDir>/setup-jest.ts'],
  testPathPattern: 'src/.*\\.spec\\.ts$',
  transform: { '^.+\\.(ts|mjs|js|html)$': ['jest-preset-angular', { tsconfig: 'tsconfig.spec.json' }] }
};

// setup-jest.ts
import 'jest-preset-angular/setup-jest';
```

Component tests use `TestBed.configureTestingModule({ imports: [StandaloneComponent] })` — no
`NgModule` wrappers required.

**Rationale**: `jest-preset-angular` is the community standard for Angular + Jest; v14 adds
official support for standalone components and the esbuild compiler transform.

**Alternatives Considered**: Karma/Jasmine (Angular CLI default pre-17) — being deprecated; slower
in CI; Vitest — limited Angular zone.js integration in 2026.

---

## Summary: All Unknowns Resolved

| RQ | Question | Status |
|----|----------|--------|
| RQ-001 | Angular 21 feature availability | ✅ Resolved |
| RQ-002 | Tailwind CSS + Angular CLI | ✅ Resolved |
| RQ-003 | 401 → silent refresh → retry | ✅ Resolved |
| RQ-004 | Signals as Pinia replacement | ✅ Resolved |
| RQ-005 | `@defer` trigger strategy | ✅ Resolved |
| RQ-006 | Jest setup for Angular 21 | ✅ Resolved |

No NEEDS CLARIFICATION items remain. Phase 1 design may proceed.
