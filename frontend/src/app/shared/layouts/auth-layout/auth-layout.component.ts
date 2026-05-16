import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-auth-layout',
  standalone: true,
  imports: [RouterLink, RouterOutlet],
  template: `
    <section class="min-h-screen bg-slate-50">
      <div class="mx-auto grid min-h-screen max-w-7xl gap-8 px-4 py-8 sm:px-6 lg:grid-cols-[1fr_480px] lg:px-8">
        <section class="relative hidden overflow-hidden rounded-3xl bg-slate-950 text-white shadow-2xl lg:block">
          <img
            src="https://images.unsplash.com/photo-1551632436-cbf8dd35adfa?auto=format&fit=crop&w=1600&q=80"
            alt="Hotel lobby"
            class="absolute inset-0 h-full w-full object-cover opacity-60"
          />
          <div class="absolute inset-0 bg-gradient-to-t from-slate-950 via-slate-950/65 to-slate-950/10"></div>
          <div class="relative flex h-full flex-col justify-between p-10">
            <a routerLink="/" class="flex items-center gap-3">
              <span class="grid h-11 w-11 place-items-center rounded-xl bg-teal-500 text-xl font-black">A</span>
              <span class="text-lg font-black">Atithi Suite</span>
            </a>
            <div class="max-w-xl">
              <p class="text-sm font-bold uppercase tracking-wide text-teal-200">Customer account</p>
              <h1 class="mt-3 text-5xl font-black leading-tight">Trips, invoices, and cancellations in one place.</h1>
              <p class="mt-4 text-base leading-7 text-slate-100">A clean account experience for guests before and after checkout.</p>
            </div>
          </div>
        </section>

        <main class="grid content-center">
          <div class="mb-6 flex items-center justify-between lg:hidden">
            <a routerLink="/" class="flex items-center gap-3">
              <span class="grid h-10 w-10 place-items-center rounded-xl bg-teal-600 font-black text-white">A</span>
              <span class="font-black text-slate-950">Atithi Suite</span>
            </a>
          </div>
          <router-outlet />
        </main>
      </div>
    </section>
  `,
})
export class AuthLayoutComponent {}
