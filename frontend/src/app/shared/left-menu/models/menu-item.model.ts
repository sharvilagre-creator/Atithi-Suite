export type LeftMenuViewport = 'mobile' | 'tablet' | 'desktop' | 'large';

export type LeftMenuPermissionMode = 'all' | 'any';

export type LeftMenuLinkTarget = '_blank' | '_self' | '_parent' | '_top';

export type LeftMenuIconClass =
  | `submenu-${string}`
  | 'home'
  | 'setup'
  | 'security'
  | 'dashboard'
  | 'clients'
  | 'accounts'
  | 'billing'
  | 'housekeeping'
  | 'communication'
  | 'distribution'
  | 'plans'
  | 'admin'
  | 'settings'
  | 'help'
  | 'reports'
  | 'external'
  | 'master-property'
  | 'master-room'
  | 'master-amenity'
  | 'master-rate'
  | 'master-guest'
  | 'master-channel'
  | 'master-promotion'
  | string;

export interface LeftMenuItem {
  readonly id: string;
  readonly label: string;
  readonly iconClass?: LeftMenuIconClass;
  readonly route?: string;
  readonly externalUrl?: string;
  readonly target?: LeftMenuLinkTarget;
  readonly rel?: string;
  readonly activeMatchRoutes?: readonly string[];
  readonly children?: readonly LeftMenuItem[];
  readonly sequence?: number;
  readonly accessScope?: string;
  readonly permissions?: readonly string[];
  readonly permissionMode?: LeftMenuPermissionMode;
  readonly featureFlags?: readonly string[];
  readonly visibleOn?: readonly LeftMenuViewport[];
  readonly disabled?: boolean;
  readonly hidden?: boolean;
  readonly badge?: string | number;
  readonly description?: string;
}

export interface LeftMenuConfig {
  readonly productName?: string;
  readonly version?: string;
  readonly featureFlags?: readonly string[];
  readonly items: readonly LeftMenuItem[];
}

export interface LeftMenuVisibilityContext {
  readonly permissions: readonly string[];
  readonly featureFlags: readonly string[];
  readonly viewport: LeftMenuViewport;
}

export interface BackendLeftMenuItem {
  readonly id?: string;
  readonly menuId?: string;
  readonly menuCode?: string;
  readonly label?: string;
  readonly menuName?: string;
  readonly icon?: string | null;
  readonly iconClass?: string | null;
  readonly route?: string | null;
  readonly routePath?: string | null;
  readonly externalUrl?: string | null;
  readonly target?: LeftMenuLinkTarget | null;
  readonly displayOrder?: number;
  readonly sequence?: number;
  readonly accessScope?: string | null;
  readonly permissions?: readonly string[] | null;
  readonly permissionMode?: LeftMenuPermissionMode | null;
  readonly featureFlags?: readonly string[] | null;
  readonly visibleOn?: readonly LeftMenuViewport[] | null;
  readonly canView?: boolean;
  readonly disabled?: boolean;
  readonly hidden?: boolean;
  readonly children?: readonly BackendLeftMenuItem[] | null;
}

export interface LeftMenuSelectionEvent {
  readonly item: LeftMenuItem;
  readonly source: 'mouse' | 'keyboard' | 'program';
}

export interface LeftMenuToggleEvent {
  readonly item: LeftMenuItem;
  readonly expanded: boolean;
}
