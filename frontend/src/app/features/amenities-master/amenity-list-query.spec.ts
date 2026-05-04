import { convertToParamMap } from '@angular/router';
import { parseListQuery, sortExpression, toQueryParams } from './amenity-list-query';

describe('amenity list query helpers', () => {
  it('parses positive list query values and trims search text', () => {
    const query = parseListQuery(
      convertToParamMap({
        page: '3',
        size: '50',
        sort: 'name:desc',
        search: '  wifi  ',
      })
    );

    expect(query).toEqual({
      page: 3,
      size: 50,
      sort: 'name:desc',
      search: 'wifi',
    });
  });

  it('falls back to defaults for invalid page and size values', () => {
    const query = parseListQuery(convertToParamMap({ page: '0', size: '-1' }), {
      page: 2,
      size: 10,
      sort: 'categoryName:asc',
    });

    expect(query.page).toBe(2);
    expect(query.size).toBe(10);
    expect(query.sort).toBe('categoryName:asc');
  });

  it('serializes query params without blank search values', () => {
    const params = toQueryParams(
      { page: 0, size: 0, sort: 'displayOrder:asc', search: '  ' },
      { hotelId: 'hotel-1' }
    );

    expect(params).toEqual({
      hotelId: 'hotel-1',
      page: 1,
      size: 8,
      sort: 'displayOrder:asc',
    });
  });

  it('builds sort expressions only when a direction is present', () => {
    expect(sortExpression('name', 'asc')).toBe('name:asc');
    expect(sortExpression('name', '')).toBeUndefined();
  });
});
