import { routes } from './app.routes';
import { HelpCenterPageComponent } from './features/help-center/help-center-page.component';

describe('public hotel routes', () => {
  it('registers the luxury public booking route set', () => {
    const publicShell = routes.find(route => route.path === '');
    const childPaths = publicShell?.children?.map(route => route.path);

    expect(childPaths).toContain('');
    expect(childPaths).toContain('booking-search');
    expect(childPaths).toContain('accommodation');
    expect(childPaths).toContain('accommodation/:roomId');
    expect(childPaths).toContain('gallery');
    expect(childPaths).toContain('contact');
  });

  it('redirects legacy hotel search and keeps localized hotel detail routes active', () => {
    const publicShell = routes.find(route => route.path === '');
    const hotelsRoute = publicShell?.children?.find(route => route.path === 'hotels');
    const searchRoute = hotelsRoute?.children?.find(route => route.path === 'search');
    const detailRoute = hotelsRoute?.children?.find(route => route.path === ':id');

    expect(searchRoute?.redirectTo).toBe('/booking-search');
    expect(detailRoute?.loadComponent).toBeDefined();
  });
});

describe('admin routes', () => {
  it('redirects the admin shell default route to the dashboard', () => {
    const adminShell = routes.find(route => route.path === 'admin');
    const defaultRoute = adminShell?.children?.find(route => route.path === '');

    expect(defaultRoute?.redirectTo).toBe('dashboard');
  });

  it('redirects the legacy admin overview route to the dashboard', () => {
    const adminShell = routes.find(route => route.path === 'admin');
    const overviewRoute = adminShell?.children?.find(route => route.path === 'overview');

    expect(overviewRoute?.redirectTo).toBe('dashboard');
  });

  it('registers the missing translation dashboard route', () => {
    const adminShell = routes.find(route => route.path === 'admin');
    const route = adminShell?.children?.find(route => route.path === 'localization/missing-translations');

    expect(route).toBeDefined();
    expect(route?.canActivate?.length).toBeGreaterThan(0);
  });

  it('registers Help Center routes inside the admin and owner shells', async () => {
    const adminShell = routes.find(route => route.path === 'admin');
    const ownerShell = routes.find(route => route.path === 'owner');
    const adminHelp = adminShell?.children?.find(route => route.path === 'help');
    const ownerHelp = ownerShell?.children?.find(route => route.path === 'help');

    expect(await adminHelp?.loadComponent?.()).toBe(HelpCenterPageComponent);
    expect(await ownerHelp?.loadComponent?.()).toBe(HelpCenterPageComponent);
  });
});
