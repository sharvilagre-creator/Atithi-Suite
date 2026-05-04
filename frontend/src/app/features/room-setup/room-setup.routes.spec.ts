import { routes } from '../../app.routes';
import { ROOM_SETUP_ROUTES } from './room-setup.routes';

describe('Room setup routes', () => {
  it('registers admin and owner property room setup routes', () => {
    const ownerRoute = routes.find(route => route.path === 'owner');
    const adminRoute = routes.find(route => route.path === 'admin');

    expect(ownerRoute?.children?.some(route => route.path === 'property/rooms')).toBe(true);
    expect(adminRoute?.children?.some(route => route.path === 'property/rooms')).toBe(true);
  });

  it('orders the shell child routes by room setup tab sequence', () => {
    const children = ROOM_SETUP_ROUTES[0].children ?? [];

    expect(children.map(route => route.path)).toEqual([
      '',
      'bed-types',
      'room-view-types',
      'floors',
      'room-types',
      'rooms',
      'bulk-create',
      'status-update',
      'photo-upload',
    ]);
  });
});
