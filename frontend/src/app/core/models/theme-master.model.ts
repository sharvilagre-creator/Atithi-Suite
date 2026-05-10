import type { PagedResult } from './room-setup.model';

export interface ThemeListQuery {
  page: number;
  size: number;
  search?: string;
  status?: string;
  sort?: string;
}

export type ThemePagedResult<T> = PagedResult<T>;

export interface ThemeListItem {
  id: string;
  themeName: string;
  status: string;
  isCurrent: boolean;
  modifiedOnUtc?: string | null;
}

export interface ThemeDetail extends ThemeListItem {
  settings: ThemeSetting[];
  assets: ThemeAsset[];
}

export interface UpsertThemeRequest {
  themeName: string;
  status?: string | null;
  settings: ThemeSettingValue[];
}

export interface ThemeStatusRequest {
  status: string;
}

export interface ThemeSettingValue {
  key: string;
  value?: string | null;
}

export interface ThemeSetting {
  key: string;
  type: string;
  value?: string | null;
  label: string;
  group: string;
  displayOrder: number;
}

export interface ThemeAsset {
  key: string;
  fileName: string;
  originalFileName: string;
  publicUrl: string;
  contentType: string;
  sizeBytes: number;
}

export interface ThemeLookups {
  statuses: string[];
  fontFamilies: string[];
  fontWeights: string[];
  fontSizes: string[];
  settingGuidance: ThemeSettingGuidance[];
}

export interface ThemeSettingGuidance {
  number: number;
  key: string;
  label: string;
  group: string;
  type: string;
  defaultValue?: string | null;
}

export interface CurrentTheme {
  id?: string | null;
  themeName: string;
  titleText: string;
  cssVariables: Record<string, string>;
  assets: ThemeCurrentAssets;
  tileBackgrounds: Record<string, TileBackground>;
}

export interface ThemeCurrentAssets {
  siteLogoUrl?: string | null;
  siteBackgroundImageUrl?: string | null;
  faviconUrl?: string | null;
}

export interface TileBackground {
  color?: string | null;
  imageUrl?: string | null;
}

export interface ThemeErrorResponse {
  message: string;
  errors?: Record<string, string[]>;
}

export interface ThemeFontSetting {
  family: string;
  size: string;
  weight: string;
  color: string;
}
