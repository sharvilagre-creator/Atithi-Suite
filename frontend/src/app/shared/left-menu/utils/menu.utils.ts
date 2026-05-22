import type {
  BackendLeftMenuItem,
  LeftMenuConfig,
  LeftMenuItem,
  LeftMenuVisibilityContext,
} from '../models/menu-item.model';

const DEFAULT_PERMISSION_MODE = 'any';

export function isLeftMenuConfig(value: unknown): value is LeftMenuConfig {
  return Boolean(value && typeof value === 'object' && Array.isArray((value as LeftMenuConfig).items));
}

export function normalizeMenuItems(items: readonly LeftMenuItem[]): readonly LeftMenuItem[] {
  return [...items]
    .map(item => ({
      ...item,
      children: item.children ? normalizeMenuItems(item.children) : undefined,
    }))
    .sort((left, right) => {
      const sequenceSort = (left.sequence ?? Number.MAX_SAFE_INTEGER) - (right.sequence ?? Number.MAX_SAFE_INTEGER);

      if (sequenceSort !== 0) {
        return sequenceSort;
      }

      return left.label.localeCompare(right.label);
    });
}

export function mapBackendMenuItems(items: readonly BackendLeftMenuItem[]): readonly LeftMenuItem[] {
  return normalizeMenuItems(
    items
      .filter(item => item.canView !== false)
      .map(item => {
        const id =
          item.id ??
          normalizeBackendIconId(item.icon ?? item.iconClass) ??
          normalizeBackendMenuCode(item.menuCode) ??
          item.menuId ??
          item.label ??
          item.menuName ??
          `menu-${item.sequence ?? item.displayOrder ?? 'item'}`;
        const label = item.label ?? item.menuName ?? item.menuCode ?? id;

        return {
          id,
          label,
          iconClass: item.iconClass ?? item.icon ?? undefined,
          route: item.route ?? item.routePath ?? undefined,
          externalUrl: item.externalUrl ?? undefined,
          target: item.target ?? undefined,
          sequence: item.sequence ?? item.displayOrder,
          accessScope: item.accessScope ?? item.menuCode ?? id,
          permissions: item.permissions ?? undefined,
          permissionMode: item.permissionMode ?? undefined,
          featureFlags: item.featureFlags ?? undefined,
          visibleOn: item.visibleOn ?? undefined,
          disabled: item.disabled,
          hidden: item.hidden,
          children: item.children ? mapBackendMenuItems(item.children) : undefined,
        } satisfies LeftMenuItem;
      })
  );
}

export function filterMenuItems(
  items: readonly LeftMenuItem[],
  context: LeftMenuVisibilityContext
): readonly LeftMenuItem[] {
  return normalizeMenuItems(items)
    .map(item => filterMenuItem(item, context))
    .filter((item): item is LeftMenuItem => item !== null);
}

export function filterMenuItem(
  item: LeftMenuItem,
  context: LeftMenuVisibilityContext
): LeftMenuItem | null {
  if (!isMenuItemAllowed(item, context)) {
    return null;
  }

  const children = item.children
    ?.map(child => filterMenuItem(child, context))
    .filter((child): child is LeftMenuItem => child !== null);

  if (item.children && !children?.length && !item.route && !item.externalUrl) {
    return null;
  }

  return {
    ...item,
    children,
  };
}

export function isMenuItemAllowed(item: LeftMenuItem, context: LeftMenuVisibilityContext): boolean {
  if (item.hidden) {
    return false;
  }

  if (item.visibleOn?.length && !item.visibleOn.includes(context.viewport)) {
    return false;
  }

  if (!hasFeatureFlags(item.featureFlags, context.featureFlags)) {
    return false;
  }

  return hasPermissions(item.permissions, context.permissions, item.permissionMode);
}

export function hasFeatureFlags(
  requiredFlags: readonly string[] | undefined,
  availableFlags: readonly string[]
): boolean {
  if (!requiredFlags?.length) {
    return true;
  }

  const enabled = new Set(availableFlags.map(flag => normalizeKey(flag)));
  return requiredFlags.every(flag => enabled.has(normalizeKey(flag)));
}

export function hasPermissions(
  requiredPermissions: readonly string[] | undefined,
  grantedPermissions: readonly string[],
  mode = DEFAULT_PERMISSION_MODE
): boolean {
  if (!requiredPermissions?.length) {
    return true;
  }

  const granted = new Set(grantedPermissions.map(permission => normalizeKey(permission)));
  const hasPermission = (permission: string) => granted.has(normalizeKey(permission));

  return mode === 'all'
    ? requiredPermissions.every(hasPermission)
    : requiredPermissions.some(hasPermission);
}

export function flattenMenuItems(
  items: readonly LeftMenuItem[],
  openIds: readonly string[] = [],
  includeClosedChildren = false
): readonly LeftMenuItem[] {
  const open = new Set(openIds);
  const flattened: LeftMenuItem[] = [];

  for (const item of items) {
    flattened.push(item);

    if (item.children?.length && (includeClosedChildren || open.has(item.id))) {
      flattened.push(...flattenMenuItems(item.children, openIds, includeClosedChildren));
    }
  }

  return flattened;
}

export function findMenuItemById(
  items: readonly LeftMenuItem[],
  itemId: string
): LeftMenuItem | undefined {
  for (const item of items) {
    if (item.id === itemId) {
      return item;
    }

    const child = item.children ? findMenuItemById(item.children, itemId) : undefined;

    if (child) {
      return child;
    }
  }

  return undefined;
}

export function findActiveMenuPath(
  items: readonly LeftMenuItem[],
  url: string
): readonly LeftMenuItem[] {
  for (const item of items) {
    if (isLeftMenuItemActive(item, url)) {
      return [item];
    }

    if (item.children?.length) {
      const childPath = findActiveMenuPath(item.children, url);

      if (childPath.length) {
        return [item, ...childPath];
      }
    }
  }

  return [];
}

export function isLeftMenuItemActive(item: LeftMenuItem, url: string): boolean {
  const cleanUrl = stripQueryAndFragment(url);
  const routeMatches = Boolean(
    item.route && (cleanUrl === item.route || cleanUrl.startsWith(`${item.route}/`))
  );
  const activeMatchRoutes = item.activeMatchRoutes ?? [];

  return routeMatches || activeMatchRoutes.some(route => cleanUrl === route || cleanUrl.startsWith(`${route}/`));
}

export function hasChildMenuItems(item: LeftMenuItem): boolean {
  return Boolean(item.children?.length);
}

export function getMenuItemRel(item: LeftMenuItem): string | null {
  if (item.rel) {
    return item.rel;
  }

  return item.target === '_blank' ? 'noopener noreferrer' : null;
}

export function normalizeKey(value: string): string {
  return value.trim().toLowerCase();
}

function normalizeBackendMenuCode(value: string | null | undefined): string | undefined {
  const normalized = value?.trim().toLowerCase().replace(/_/g, '-');

  if (!normalized) {
    return undefined;
  }

  const withoutPortal = normalized.replace(/^(admin|owner)-/, '');
  return withoutPortal === 'housekeeping-maintenance' ? 'housekeeping' : withoutPortal;
}

function normalizeBackendIconId(value: string | null | undefined): string | undefined {
  const normalized = value?.trim().toLowerCase();

  if (!normalized?.startsWith('submenu-') || !/^[a-z0-9-]+$/.test(normalized)) {
    return undefined;
  }

  return normalized.slice('submenu-'.length);
}

function stripQueryAndFragment(url: string): string {
  const queryIndex = url.search(/[?#]/);
  return queryIndex === -1 ? url : url.slice(0, queryIndex);
}
