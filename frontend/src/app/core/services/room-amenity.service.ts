import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class RoomAmenityService {
  private readonly http = inject(HttpClient);

  listRoomAmenities(roomId: string) {
    return this.http.get(`/api/v1/rooms/${roomId}/amenities`);
  }
}
