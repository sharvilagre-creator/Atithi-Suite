import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="min-h-screen flex flex-col items-center justify-center bg-gray-50 px-4">
      <h1 class="text-6xl font-bold text-primary mb-4">404</h1>
      <p class="text-xl text-gray-600 mb-8">Page Not Found</p>
      <a routerLink="/" class="px-6 py-3 bg-primary text-white rounded-lg hover:bg-primary-dark transition-colors">
        Go Home
      </a>
    </div>
  `,
})
export class NotFoundComponent {}
