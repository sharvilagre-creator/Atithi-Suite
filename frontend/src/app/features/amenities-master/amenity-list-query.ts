import { ParamMap, Params } from '@angular/router';
import type { ListQuery } from '../../core/models/amenity.model';

export const DEFAULT_LIST_QUERY: ListQuery = {
  page: 1,
  size: 8,
  sort: 'displayOrder:asc',
  search: '',
};

export function parseListQuery(paramMap: ParamMap, defaults: Partial<ListQuery> = {}): ListQuery {
  const merged = { ...DEFAULT_LIST_QUERY, ...defaults };
  const page = parsePositiveInt(paramMap.get('page'), merged.page);
  const size = parsePositiveInt(paramMap.get('size'), merged.size);
  const sort = paramMap.get('sort') ?? merged.sort;
  const search = (paramMap.get('search') ?? merged.search ?? '').trim();

  return { page, size, sort, search };
}

export function toQueryParams(query: ListQuery, extra: Params = {}): Params {
  const params: Params = {
    ...extra,
    page: Math.max(1, query.page || 1),
    size: Math.max(1, query.size || DEFAULT_LIST_QUERY.size),
  };

  if (query.sort) params['sort'] = query.sort;
  if (query.search?.trim()) params['search'] = query.search.trim();

  return params;
}

export function sortExpression(active: string, direction: string): string | undefined {
  return active && direction ? `${active}:${direction}` : undefined;
}

function parsePositiveInt(value: string | null, fallback: number): number {
  const parsed = Number.parseInt(value ?? '', 10);
  return Number.isFinite(parsed) && parsed > 0 ? parsed : fallback;
}
