import { TestBed } from '@angular/core/testing';
import { App } from './app';
import { authGuard } from './core/guards/auth.guard';
import { routes } from './app.routes';
import type { Route, Routes } from '@angular/router';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
    }).compileComponents();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    expect(app).toBeTruthy();
  });

  it('should render the router outlet', async () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('router-outlet')).toBeTruthy();
  });

  it('declares public customer website routes outside the admin shell', () => {
    for (const path of ['', 'booking-search', 'accommodation', 'accommodation/:roomId']) {
      const route = routeFor(path);
      const loader = route.loadComponent?.toString() ?? '';

      expect(route.canActivate ?? []).not.toContain(authGuard);
      expect(loader).not.toContain('features/admin');
      expect(loader).not.toContain('admin-layout');
    }
  });

  it('guards customer self-service routes for unauthorized redirects', () => {
    for (const path of ['bookings/new', 'bookings/confirmation/:bookingId', 'bookings/my', 'bookings/:bookingId', 'account/profile']) {
      expect(routeFor(path).canActivate ?? []).toContain(authGuard);
    }
  });

  it('keeps customer pages out of admin route and API namespaces', () => {
    const customerRoutes = flattenRoutes(routes).filter(item =>
      item.path === '' ||
      item.path.startsWith('booking') ||
      item.path.startsWith('accommodation') ||
      item.path.startsWith('account')
    );

    expect(customerRoutes.length).toBeGreaterThan(0);
    for (const item of customerRoutes) {
      const loader = item.route.loadComponent?.toString() ?? item.route.loadChildren?.toString() ?? '';
      expect(item.path).not.toMatch(/^admin(\/|$)/);
      expect(loader).not.toContain('/api/v1/admin');
      expect(loader).not.toContain('features/admin');
      expect(loader).not.toContain('admin-layout');
    }
  });
});

function routeFor(path: string): Route {
  const match = flattenRoutes(routes).find(item => item.path === path);
  expect(match).toBeTruthy();
  return match!.route;
}

function flattenRoutes(routeList: Routes, parent = ''): Array<{ path: string; route: Route }> {
  return routeList.flatMap(route => {
    const ownPath = joinPaths(parent, route.path ?? '');
    const current = [{ path: ownPath, route }];
    return route.children ? current.concat(flattenRoutes(route.children, ownPath)) : current;
  });
}

function joinPaths(parent: string, child: string) {
  return [parent, child].filter(Boolean).join('/');
}
