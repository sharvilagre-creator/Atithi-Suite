import { PROPERTY_MANAGEMENT_ROUTES } from './property-management.routes';

describe('PROPERTY_MANAGEMENT_ROUTES', () => {
  it('includes an operational settings child route', () => {
    const children = PROPERTY_MANAGEMENT_ROUTES[0].children ?? [];

    expect(children.some(route => route.path === 'operational-settings' && route.loadComponent)).toBe(true);
  });

  it('includes a view buildings child route', () => {
    const children = PROPERTY_MANAGEMENT_ROUTES[0].children ?? [];

    expect(children.some(route => route.path === 'view-buildings' && route.loadComponent)).toBe(true);
  });

  it('includes a floors child route', () => {
    const children = PROPERTY_MANAGEMENT_ROUTES[0].children ?? [];

    expect(children.some(route => route.path === 'floors' && route.loadComponent)).toBe(true);
  });

  it('includes a booking policy settings child route', () => {
    const children = PROPERTY_MANAGEMENT_ROUTES[0].children ?? [];

    expect(children.some(route => route.path === 'booking-policy-settings' && route.loadComponent)).toBe(true);
  });
});
