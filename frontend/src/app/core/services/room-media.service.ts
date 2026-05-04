import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class RoomMediaService {
  private readonly http = inject(HttpClient);

  listPhotos(roomId: string) {
    return this.http.get(`/api/v1/rooms/${roomId}/photos`);
  }
}
