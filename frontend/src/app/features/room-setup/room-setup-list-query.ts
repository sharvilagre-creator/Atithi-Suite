import { Params } from '@angular/router';
import type { RoomSetupListQuery } from '../../core/models/room-setup.model';

export const ROOM_SETUP_DEFAULT_PAGE_SIZE = 8;

export function normalizeRoomSetupQuery(params: Params): RoomSetupListQuery {
  return {
    page: Math.max(1, Number(params['page'] ?? 1)),
    size: Math.max(1, Number(params['size'] ?? ROOM_SETUP_DEFAULT_PAGE_SIZE)),
    sort: params['sort'] ?? 'displayOrder:asc',
    search: (params['search'] ?? '').trim(),
    status: params['status'] ?? '',
  };
}
