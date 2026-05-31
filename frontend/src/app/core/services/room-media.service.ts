import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import type { RoomPhoto, RoomPhotoUpdateRequest } from '../models/room-setup.model';

export interface RoomPhotoUploadOptions {
  altText?: string | null;
  displayOrder?: number | null;
  status?: string | null;
}

@Injectable({ providedIn: 'root' })
export class RoomMediaService {
  private readonly http = inject(HttpClient);

  listPhotos(roomId: string) {
    return this.http.get<RoomPhoto[]>(`/api/v1/rooms/${roomId}/photos`);
  }

  uploadPhoto(roomId: string, file: File, options: RoomPhotoUploadOptions = {}) {
    const formData = new FormData();
    formData.append('file', file);
    if (options.altText) formData.append('altText', options.altText.trim());
    if (options.displayOrder !== undefined && options.displayOrder !== null) {
      formData.append('displayOrder', String(options.displayOrder));
    }
    if (options.status) formData.append('status', options.status);
    return this.http.post<RoomPhoto>(`/api/v1/rooms/${roomId}/photos`, formData);
  }

  updatePhoto(roomId: string, photoId: string, request: RoomPhotoUpdateRequest) {
    return this.http.put<RoomPhoto>(`/api/v1/rooms/${roomId}/photos/${photoId}`, request);
  }

  deletePhoto(roomId: string, photoId: string) {
    return this.http.delete<void>(`/api/v1/rooms/${roomId}/photos/${photoId}`);
  }

  setPrimaryPhoto(roomId: string, photoId: string) {
    return this.http.post<RoomPhoto>(`/api/v1/rooms/${roomId}/photos/${photoId}/primary`, {});
  }
}
