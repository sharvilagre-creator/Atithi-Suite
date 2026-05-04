import { Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-public-layout',
  standalone: true,
  imports: [RouterLink, RouterOutlet],
  template: `
    <div class="min-h-screen flex flex-col">
      <nav class="bg-primary text-white px-6 py-4 flex items-center justify-between shadow-md">
        <a routerLink="/" class="text-xl font-bold tracking-wide">Atithi Suite</a>
        <div class="flex items-center gap-4 text-sm">
          @if (auth.isAuthenticated()) {
            @if (auth.isOwner()) {
              <a routerLink="/owner/dashboard" class="hover:text-accent transition-colors">Dashboard</a>
            }
            @if (auth.isAdmin()) {
              <a routerLink="/admin/overview" class="hover:text-accent transition-colors">Admin</a>
            }
            @if (auth.isCustomer()) {
              <a routerLink="/bookings/my" class="hover:text-accent transition-colors">My Bookings</a>
            }
            <span class="text-gray-300">{{ auth.currentUser()?.name }}</span>
            <button (click)="logout()" class="bg-accent text-white px-3 py-1 rounded-lg hover:bg-accent-dark transition-colors">
              Logout
            </button>
          } @else {
            <a routerLink="/auth/login" class="hover:text-accent transition-colors">Sign In</a>
            <a routerLink="/auth/register" class="bg-accent text-white px-3 py-1 rounded-lg hover:bg-accent-dark transition-colors">
              Register
            </a>
          }
        </div>
      </nav>
      <main class="flex-1">
        <router-outlet />
      </main>
      <footer class="bg-gray-800 text-gray-400 text-center py-4 text-sm">
        © 2026 Atithi Suite. All rights reserved.
      </footer>
    </div>
  `,
})
export class PublicLayoutComponent {
  readonly auth = inject(AuthService);

  logout() {
    this.auth.logout().subscribe();
  }
}
