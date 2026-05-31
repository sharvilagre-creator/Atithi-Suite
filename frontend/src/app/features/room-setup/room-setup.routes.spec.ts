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
      'room-types',
      'bed-types',
      'room-view-types',
      'rooms',
      'bulk-create',
      'import',
      'status-update',
      'photo-upload',
      'amenities',
      'reports',
      'status-history',
    ]);
  });

  it('does not register the legacy room setup floors route', () => {
    const children = ROOM_SETUP_ROUTES[0].children ?? [];

    expect(children.some(route => route.path === 'floors')).toBe(false);
  });

  it('wires room master list, add, edit, and view child routes', () => {
    const children = ROOM_SETUP_ROUTES[0].children ?? [];
    const roomRoute = children.find(route => route.path === 'rooms');

    expect(roomRoute?.children?.map(route => route.path)).toEqual([
      '',
      'add',
      ':roomId/edit',
      ':roomId/view',
    ]);
  });
});
