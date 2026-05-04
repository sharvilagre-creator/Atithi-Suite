import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export interface AdminStats {
  totalUsers: number;
  totalActiveHotels: number;
  totalBookings: number;
  totalRevenue: number;
}

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);

  getStats() {
    return this.http.get<AdminStats>('/api/dashboard/admin');
  }
}
