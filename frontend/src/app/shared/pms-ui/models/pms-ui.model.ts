export type PmsViewport = 'small-mobile' | 'mobile' | 'tablet' | 'compact-desktop' | 'desktop';

export interface PmsBreakpointProfile {
  viewport: PmsViewport;
  minWidth: number;
  maxWidth?: number;
  navigationMode: 'sidebar' | 'rail' | 'drawer';
  ribbonMode: 'full' | 'scroll' | 'collapsed';
  gridMode: 'table' | 'scroll-table' | 'cards';
  formColumns: 1 | 2 | 3 | 4;
}

export interface PmsShellState {
  portal: 'admin' | 'owner';
  navOpen: boolean;
  navExpanded: boolean;
  navRailHidden: boolean;
  filterDrawerOpen: boolean;
  accountMenuOpen: boolean;
  viewport: PmsViewport;
}

export interface PmsCommandGroup {
  id: string;
  label: string;
  commands: PmsCommand[];
}

export interface PmsCommand {
  id: string;
  label: string;
  icon?: string;
  title?: string;
  disabled?: boolean;
  primary?: boolean;
}

export interface PmsFilterChip {
  id: string;
  label: string;
  valueLabel: string;
  removable: boolean;
}

export interface PmsSearchToolbarState {
  query: string;
  placeholder: string;
  filterChips: PmsFilterChip[];
  busy?: boolean;
}

export interface PmsDataGridColumn {
  id: string;
  label: string;
  sortable?: boolean;
  priority: 'primary' | 'secondary' | 'detail' | 'action';
  align?: 'start' | 'end' | 'center';
  width?: string;
}

export interface PmsDataGridState {
  selectedRowId?: string | number;
  sortColumn?: string;
  sortDirection?: 'asc' | 'desc';
  loading?: boolean;
  emptyMessage?: string;
}

export interface PmsPagerState {
  pageIndex: number;
  pageSize: number;
  totalRecords: number;
  pageSizeOptions: number[];
}

export interface PmsFormGridConfig {
  density: 'compact' | 'comfortable';
  desktopColumns: 2 | 3 | 4;
  tabletColumns: 1 | 2;
  mobileColumns: 1;
}

export interface PmsActionMenuItem {
  id: string;
  label: string;
  icon?: string;
  disabled?: boolean;
  destructive?: boolean;
}
