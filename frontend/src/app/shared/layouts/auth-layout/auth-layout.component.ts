import { Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-auth-layout',
  standalone: true,
  imports: [RouterLink, RouterOutlet],
  template: `
    <section class="min-h-[100dvh] bg-[#f6f8fb] text-slate-950">
      <div class="mx-auto grid min-h-[100dvh] w-full max-w-[1240px] items-center gap-8 px-5 py-8 sm:px-8 lg:grid-cols-[minmax(0,1.05fr)_minmax(420px,460px)] xl:gap-10">
        <section class="relative hidden h-[calc(100dvh-5rem)] min-h-[620px] max-h-[760px] overflow-hidden rounded-lg bg-slate-950 text-white shadow-[0_24px_80px_rgba(15,23,42,.22)] lg:block">
          <img
            src="https://images.unsplash.com/photo-1551632436-cbf8dd35adfa?auto=format&fit=crop&w=1600&q=80"
            alt="Hotel lobby"
            class="absolute inset-0 h-full w-full object-cover opacity-70"
          />
          <div class="absolute inset-0 bg-gradient-to-t from-slate-950 via-slate-950/70 to-slate-950/20"></div>
          <div class="relative flex h-full flex-col justify-between p-9 xl:p-10">
            <a routerLink="/" class="flex items-center gap-3">
              <span class="grid h-11 w-11 place-items-center rounded-lg bg-teal-500 text-xl font-black">A</span>
              <span class="text-lg font-black">Atithi Suite</span>
            </a>
            <div class="max-w-[560px]">
              <p class="text-sm font-bold uppercase text-teal-200">Customer account</p>
              <h1 class="mt-3 text-4xl font-black leading-tight xl:text-5xl">Trips, invoices, and cancellations in one place.</h1>
              <p class="mt-4 max-w-lg text-base leading-7 text-slate-100">A clean account experience for guests before and after checkout.</p>
            </div>
          </div>
        </section>

        <main class="mx-auto flex w-full max-w-[460px] flex-col justify-center">
          <div class="mb-8 flex items-center justify-between lg:hidden">
            <a routerLink="/" class="flex items-center gap-3">
              <span class="grid h-10 w-10 place-items-center rounded-lg bg-teal-600 font-black text-white">A</span>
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
