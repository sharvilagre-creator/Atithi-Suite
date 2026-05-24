# Quickstart — Angular 21 Frontend Migration

**Plan**: [plan.md](plan.md) | **Date**: 2026-05-01

---

## Prerequisites

| Tool | Minimum Version | Check Command |
|------|----------------|---------------|
| Node.js | 20 LTS | `node --version` |
| npm | 10 | `npm --version` |
| Angular CLI | 21 | `ng version` |
| .NET SDK | 8.0 | `dotnet --version` |
| SQL Server | 2019 (LocalDB OK) | `sqllocaldb info` |

Install Angular CLI globally if not present:

```bash
npm install -g @angular/cli@latest
```

---

## 1. Clone / Open the Repository

```bash
git clone <repo-url>
cd atithi-suite-spec
git checkout 002-angular-21-frontend-migration
```

---

## 2. Start the Backend API

The backend is unchanged. Start it first so the frontend can communicate with it.

```bash
cd src/AtithiSuite.API
dotnet run
# API runs at https://localhost:5001 / http://localhost:5000
```

Verify the database is seeded:

```bash
# SQL Server (LocalDB)
sqllocaldb start MSSQLLocalDB
# Run database/01_CreateDatabase.sql through database/05_SeedData.sql once
```

---

## 3. Scaffold the Angular 21 Workspace

> **This step replaces the existing Vue 3 frontend.**  
> Run from the repository root. The `frontend/` folder will be overwritten.

```bash
# Remove old Vue project
Remove-Item -Recurse -Force frontend

# Create new Angular workspace (no routing flag – we define routes manually)
ng new atithi-suite-frontend `
  --directory frontend `
  --style css `
  --standalone `
  --routing false `
  --skip-git `
  --package-manager npm

cd frontend
```

---

## 4. Install Dependencies

```bash
# Tailwind CSS
npm install -D tailwindcss postcss autoprefixer
npx tailwindcss init

# Date utility
npm install date-fns

# Testing
npm install -D jest jest-environment-jsdom jest-preset-angular @types/jest

# Optional: Angular Material (form controls, modals)
ng add @angular/material
```

---

## 5. Configure Tailwind CSS

Edit `tailwind.config.js`:

```js
/** @type {import('tailwindcss').Config} */
module.exports = {
  content: ['./src/**/*.{html,ts}'],
  theme: {
    extend: {
      colors: {
        primary: '#1E3A5F',    // matches existing Vue palette
        accent:  '#D4A853',
      },
    },
  },
  plugins: [],
};
```

Add Tailwind directives to `src/styles.css`:

```css
@tailwind base;
@tailwind components;
@tailwind utilities;
```

Add `postcss.config.js` at workspace root:

```js
module.exports = {
  plugins: {
    tailwindcss: {},
    autoprefixer: {},
  },
};
```

---

## 6. Configure Jest

Create `jest.config.js` at workspace root:

```js
module.exports = {
  preset: 'jest-preset-angular',
  setupFilesAfterFramework: ['<rootDir>/setup-jest.ts'],
  testEnvironment: 'jsdom',
  transform: {
    '^.+\\.(ts|mjs|js|html)$': [
      'jest-preset-angular',
      { tsconfig: '<rootDir>/tsconfig.spec.json' },
    ],
  },
  moduleNameMapper: {
    '^@core/(.*)$': '<rootDir>/src/app/core/$1',
    '^@features/(.*)$': '<rootDir>/src/app/features/$1',
    '^@shared/(.*)$': '<rootDir>/src/app/shared/$1',
  },
};
```

Create `setup-jest.ts`:

```typescript
import 'jest-preset-angular/setup-jest';
```

Update `tsconfig.spec.json`:

```jsonc
{
  "extends": "./tsconfig.json",
  "compilerOptions": {
    "outDir": "./out-tsc/spec",
    "types": ["jest"]
  },
  "include": ["src/**/*.spec.ts", "src/**/*.d.ts", "setup-jest.ts"]
}
```

Update `package.json` scripts:

```json
{
  "scripts": {
    "ng": "ng",
    "start": "ng serve",
    "build": "ng build",
    "test": "jest",
    "test:watch": "jest --watch",
    "lint": "ng lint"
  }
}
```

---

## 7. Bootstrap the Application

### `src/main.ts`

```typescript
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { AppComponent } from './app/app.component';

bootstrapApplication(AppComponent, appConfig).catch(console.error);
```

### `src/app/app.config.ts`

```typescript
import { ApplicationConfig, provideZoneChangeDetection } from '@angular/core';
import { provideRouter, withViewTransitions, withComponentInputBinding } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { refreshInterceptor } from './core/http/refresh.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(
      routes,
      withViewTransitions(),
      withComponentInputBinding(),
    ),
    provideHttpClient(
      withInterceptors([authInterceptor, refreshInterceptor]),
    ),
    provideAnimationsAsync(),
  ],
};
```

### `src/app/app.routes.ts`

```typescript
import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./features/home/home.component').then(m => m.HomeComponent),
  },
  {
    path: 'hotels/search',
    loadComponent: () => import('./features/hotel-search/hotel-search.component').then(m => m.HotelSearchComponent),
  },
  {
    path: 'hotels/:id',
    loadComponent: () => import('./features/hotel-details/hotel-details.component').then(m => m.HotelDetailsComponent),
  },
  {
    path: 'bookings',
    canActivate: [authGuard],
    children: [
      {
        path: 'new',
        loadComponent: () => import('./features/booking/booking.component').then(m => m.BookingComponent),
      },
      {
        path: 'my',
        loadComponent: () => import('./features/booking/my-bookings.component').then(m => m.MyBookingsComponent),
      },
    ],
  },
  {
    path: 'auth',
    children: [
      {
        path: 'login',
        loadComponent: () => import('./features/auth/login.component').then(m => m.LoginComponent),
      },
      {
        path: 'register',
        loadComponent: () => import('./features/auth/register.component').then(m => m.RegisterComponent),
      },
    ],
  },
  {
    path: 'owner',
    canActivate: [authGuard, roleGuard('Owner')],
    children: [
      {
        path: 'dashboard',
        loadComponent: () => import('./features/owner/dashboard.component').then(m => m.DashboardComponent),
      },
      {
        path: 'hotels',
        loadComponent: () => import('./features/owner/hotels.component').then(m => m.OwnerHotelsComponent),
      },
      {
        path: 'rooms',
        loadComponent: () => import('./features/owner/rooms.component').then(m => m.OwnerRoomsComponent),
      },
      {
        path: 'bookings',
        loadComponent: () => import('./features/owner/bookings.component').then(m => m.OwnerBookingsComponent),
      },
    ],
  },
  {
    path: 'admin',
    canActivate: [authGuard, roleGuard('Admin')],
    children: [
      {
        path: 'overview',
        loadComponent: () => import('./features/admin/platform-overview.component').then(m => m.PlatformOverviewComponent),
      },
    ],
  },
  {
    path: '**',
    loadComponent: () => import('./shared/components/not-found/not-found.component').then(m => m.NotFoundComponent),
  },
];
```

---

## 8. Auth Service (Signal-Based)

```typescript
// src/app/core/auth/auth.service.ts
import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs/operators';
import type { AuthState, LoginRequest, RegisterRequest, AuthResponse } from '../models/auth.model';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http   = inject(HttpClient);
  private readonly router = inject(Router);

  readonly currentUser     = signal<AuthState | null>(null);
  readonly isAuthenticated = computed(() => this.currentUser() !== null);
  readonly isOwner         = computed(() => this.currentUser()?.role === 'Owner');
  readonly isAdmin         = computed(() => this.currentUser()?.role === 'Admin');
  readonly isCustomer      = computed(() => this.currentUser()?.role === 'Customer');
  readonly accessToken     = computed(() => this.currentUser()?.accessToken ?? null);

  login(body: LoginRequest) {
    return this.http.post<AuthResponse>('/api/auth/login', body).pipe(
      tap(res => this.currentUser.set({ userId: res.userId, email: res.email, name: res.name, role: res.role, accessToken: res.accessToken }))
    );
  }

  register(body: RegisterRequest) {
    return this.http.post<AuthResponse>('/api/auth/register', body).pipe(
      tap(res => this.currentUser.set({ userId: res.userId, email: res.email, name: res.name, role: res.role, accessToken: res.accessToken }))
    );
  }

  refresh() {
    return this.http.post<{ accessToken: string }>('/api/auth/refresh', {}).pipe(
      tap(res => this.currentUser.update(u => u ? { ...u, accessToken: res.accessToken } : null))
    );
  }

  logout() {
    return this.http.post<void>('/api/auth/logout', {}).pipe(
      tap(() => { this.currentUser.set(null); this.router.navigate(['/']); })
    );
  }
}
```

---

## 9. Auth & Refresh Interceptors

```typescript
// src/app/core/auth/auth.interceptor.ts
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthService } from './auth.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).accessToken();
  const skipUrls = ['/api/auth/login', '/api/auth/register', '/api/auth/refresh'];

  if (!token || skipUrls.some(url => req.url.includes(url))) {
    return next(req);
  }

  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
```

```typescript
// src/app/core/http/refresh.interceptor.ts
import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { BehaviorSubject, throwError } from 'rxjs';
import { catchError, filter, switchMap, take } from 'rxjs/operators';
import { AuthService } from '../auth/auth.service';
import { Router } from '@angular/router';

const isRefreshing$ = new BehaviorSubject<boolean>(false);

export const refreshInterceptor: HttpInterceptorFn = (req, next) => {
  const auth   = inject(AuthService);
  const router = inject(Router);

  return next(req).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status !== 401 || req.url.includes('/api/auth/refresh')) {
        return throwError(() => err);
      }

      if (isRefreshing$.getValue()) {
        return isRefreshing$.pipe(
          filter(v => !v), take(1),
          switchMap(() => next(req.clone({ setHeaders: { Authorization: `Bearer ${auth.accessToken()}` } })))
        );
      }

      isRefreshing$.next(true);
      return auth.refresh().pipe(
        switchMap(() => {
          isRefreshing$.next(false);
          return next(req.clone({ setHeaders: { Authorization: `Bearer ${auth.accessToken()}` } }));
        }),
        catchError(refreshErr => {
          isRefreshing$.next(false);
          auth.currentUser.set(null);
          router.navigate(['/auth/login'], { queryParams: { returnUrl: router.url } });
          return throwError(() => refreshErr);
        })
      );
    })
  );
};
```

---

## 10. Functional Route Guards

```typescript
// src/app/core/guards/auth.guard.ts
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

export const authGuard: CanActivateFn = (route, state) => {
  const auth   = inject(AuthService);
  const router = inject(Router);

  if (auth.isAuthenticated()) return true;

  return router.createUrlTree(['/auth/login'], { queryParams: { returnUrl: state.url } });
};
```

```typescript
// src/app/core/guards/role.guard.ts
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';

export const roleGuard = (requiredRole: 'Owner' | 'Admin'): CanActivateFn =>
  () => {
    const auth   = inject(AuthService);
    const router = inject(Router);

    if (auth.currentUser()?.role === requiredRole) return true;

    return router.createUrlTree(['/']);
  };
```

---

## 11. Template Control-Flow Examples

```html
<!-- @if / @else (replaces *ngIf) -->
@if (hotel()) {
  <app-hotel-card [hotel]="hotel()!" />
} @else {
  <p>Loading…</p>
}

<!-- @for / @empty (replaces *ngFor + empty state) -->
@for (hotel of hotels(); track hotel.hotelId) {
  <app-hotel-card [hotel]="hotel" />
} @empty {
  <p class="text-gray-500">No hotels found. Try adjusting your search.</p>
}

<!-- @defer (non-critical sections) -->
@defer (on viewport) {
  <app-reviews-list [hotelId]="hotelId()" />
} @placeholder {
  <div class="animate-pulse h-32 bg-gray-200 rounded"></div>
} @error {
  <p>Unable to load reviews. <button (click)="retryReviews()">Retry</button></p>
}
```

---

## 12. Environment Configuration

```typescript
// src/environments/environment.ts
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5000',
};

// src/environments/environment.production.ts
export const environment = {
  production: true,
  apiBaseUrl: 'https://api.atithisuite.com',
};
```

Configure `angular.json` to swap environments at build:

```jsonc
"configurations": {
  "production": {
    "fileReplacements": [
      { "replace": "src/environments/environment.ts", "with": "src/environments/environment.production.ts" }
    ]
  }
}
```

---

## 13. Development Commands

```bash
# Start dev server (hot reload)
ng serve

# Production build (outputs to dist/atithi-suite-frontend/)
ng build --configuration production

# Unit tests
npm test

# Test with coverage
npm test -- --coverage

# Lint
ng lint
```

---

## 14. Local Development: Proxy Configuration

To avoid CORS issues during development, add `proxy.conf.json` and reference it in `angular.json`:

```json
// proxy.conf.json
{
  "/api": {
    "target": "http://localhost:5000",
    "secure": false,
    "changeOrigin": true
  }
}
```

```jsonc
// angular.json — architect.serve.options
{ "proxyConfig": "proxy.conf.json" }
```

---

## 15. Deployment (Azure Static Web Apps)

```yaml
# staticwebapp.config.json (place in src/ — copied to dist/)
{
  "navigationFallback": {
    "rewrite": "/index.html",
    "exclude": ["/api/*", "/*.{js,css,png,ico,woff2}"]
  },
  "routes": [
    { "route": "/api/*", "allowedRoles": ["anonymous"] }
  ]
}
```

The Angular CLI build output (`dist/atithi-suite-frontend/browser/`) is deployed directly to
Azure Static Web Apps. The backend API is hosted separately as Azure App Service.
