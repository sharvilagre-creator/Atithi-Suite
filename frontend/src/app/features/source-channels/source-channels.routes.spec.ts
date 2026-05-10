import { routes } from '../../app.routes';
import { SOURCE_CHANNEL_ROUTES } from './source-channels.routes';

describe('Source channel routes', () => {
  it('registers admin and owner source channel routes', () => {
    const ownerRoute = routes.find(route => route.path === 'owner');
    const adminRoute = routes.find(route => route.path === 'admin');

    expect(ownerRoute?.children?.some(route => route.path === 'property/source-channels')).toBe(true);
    expect(adminRoute?.children?.some(route => route.path === 'property/source-channels')).toBe(true);
  });

  it('orders the shell child routes by source channel tab sequence', () => {
    const children = SOURCE_CHANNEL_ROUTES[0].children ?? [];

    expect(children.map(route => route.path)).toEqual([
      '',
      'booking-sources',
      'travel-agents-ota',
    ]);
  });
});
