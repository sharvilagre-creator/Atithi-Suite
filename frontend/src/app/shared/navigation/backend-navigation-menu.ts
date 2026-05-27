import type { UserMenu } from '../../core/models/auth.model';
import type { BackendLeftMenuItem, LeftMenuItem } from '../left-menu';
import { mapBackendMenuItems } from '../left-menu';

export type PortalNavigation = 'admin' | 'owner';

const portalPrefix: Record<PortalNavigation, string> = {
  admin: '/admin',
  owner: '/owner',
};

const ACTIVE_MATCH_ROUTES: Record<string, readonly string[]> = {
  'hotel-settings': [
    '/property/hotels/operational-settings',
  ],
  'booking-policy-settings': ['/property/hotels/booking-policy-settings'],
};

export function buildPortalLeftMenuItems(
  menus: readonly UserMenu[] | null | undefined,
  portal: PortalNavigation
): readonly LeftMenuItem[] {
  const prefix = portalPrefix[portal];
  const portalMenus = filterPortalMenus(menus ?? [], prefix);

  return enrichActiveMatches(mapBackendMenuItems(portalMenus), prefix);
}

function filterPortalMenus(menus: readonly UserMenu[], prefix: string): readonly BackendLeftMenuItem[] {
  const filtered: BackendLeftMenuItem[] = [];

  for (const menu of menus) {
    const children = filterPortalMenus(menu.children ?? [], prefix);
    const routePath = menu.routePath?.trim() || null;
    const belongsToPortal = routePath ? routePath === prefix || routePath.startsWith(`${prefix}/`) : children.length > 0;

    if (!belongsToPortal) {
      continue;
    }

    filtered.push({
      ...menu,
      routePath,
      children,
    });
  }

  return filtered;
}

function enrichActiveMatches(
  items: readonly LeftMenuItem[],
  prefix: string,
  parentAccessScope = 'menu'
): readonly LeftMenuItem[] {
  return items.map(item => {
    const activeMatchRoutes = ACTIVE_MATCH_ROUTES[item.id]?.map(path => `${prefix}${path}`) ?? item.activeMatchRoutes;
    const accessScope = `${parentAccessScope}.${item.id}`;

    return {
      ...item,
      accessScope,
      activeMatchRoutes,
      children: item.children ? enrichActiveMatches(item.children, prefix, accessScope) : undefined,
    };
  });
}
