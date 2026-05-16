import { routes } from './app.routes';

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

  it('redirects legacy hotel search routes to the public booking flow', () => {
    const publicShell = routes.find(route => route.path === '');
    const hotelsRoute = publicShell?.children?.find(route => route.path === 'hotels');
    const searchRoute = hotelsRoute?.children?.find(route => route.path === 'search');
    const detailRoute = hotelsRoute?.children?.find(route => route.path === ':id');

    expect(searchRoute?.redirectTo).toBe('/booking-search');
    expect(detailRoute?.redirectTo).toBe('/accommodation');
  });
});
