import { routes } from '../../app.routes';
import { COMMUNICATION_ROUTES } from './communication.routes';

describe('Communication routes', () => {
  it('registers admin and owner communication routes', () => {
    const ownerRoute = routes.find(route => route.path === 'owner');
    const adminRoute = routes.find(route => route.path === 'admin');

    expect(ownerRoute?.children?.some(route => route.path === 'property/communication')).toBe(true);
    expect(adminRoute?.children?.some(route => route.path === 'property/communication')).toBe(true);
  });

  it('orders the shell child routes by communication tab sequence', () => {
    const children = COMMUNICATION_ROUTES[0].children ?? [];

    expect(children.map(route => route.path)).toEqual([
      '',
      'dashboard',
      'inbox',
      'templates',
      'reminders',
      'in-app-notifications',
      'queue',
      'logs',
      'manual-send',
      'provider-settings',
      'push-devices',
      'rules',
      'notification-templates',
      'notification-queue',
      'notification-logs',
    ]);
  });
});
