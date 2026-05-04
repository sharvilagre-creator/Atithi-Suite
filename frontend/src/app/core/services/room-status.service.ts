import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class RoomStatusService {
  private readonly http = inject(HttpClient);

  getStatusHistory(roomId: string) {
    return this.http.get(`/api/v1/rooms/${roomId}/status-history`);
  }
}
