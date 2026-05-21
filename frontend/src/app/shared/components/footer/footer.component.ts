import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-footer',
  standalone: true,
  imports: [RouterLink],
  template: `
    <footer class="bg-[#090807] text-white">
      <div class="mx-auto grid max-w-[1420px] gap-10 px-5 py-14 sm:px-8 md:grid-cols-[1.2fr_.8fr_.8fr_1fr] lg:px-10">
        <div>
          <div>
            <p class="text-3xl font-black uppercase">Sai Dwarka Ashirwad</p>
            <p class="mt-1 text-sm font-bold uppercase text-[#ff8a2a]">Juhu Beach, Mumbai</p>
          </div>
          <p class="mt-5 max-w-sm text-sm leading-7 text-white/60">
            A premium beachfront hotel experience with rooms, dining, banquets, wellness, and celebrations shaped around Arabian Sea sunsets.
          </p>
        </div>
        <div>
          <h3 class="text-sm font-black uppercase text-white">Explore</h3>
          <div class="mt-4 grid gap-3 text-sm text-white/60">
            <a routerLink="/" class="hover:text-[#ff8a2a]">Home</a>
            <a routerLink="/accommodation" class="hover:text-[#ff8a2a]">Accommodation</a>
            <a routerLink="/gallery" class="hover:text-[#ff8a2a]">Gallery</a>
            <a routerLink="/contact" class="hover:text-[#ff8a2a]">Contact</a>
          </div>
        </div>
        <div>
          <h3 class="text-sm font-black uppercase text-white">Hotel</h3>
          <div class="mt-4 grid gap-3 text-sm text-white/60">
            <span>Food & Beverage</span>
            <span>Banquets</span>
            <span>Ocean View Gym</span>
            <span>Plan a Wedding</span>
          </div>
        </div>
        <div>
          <h3 class="text-sm font-black uppercase text-white">Reservations</h3>
          <div class="mt-4 grid gap-3 text-sm text-white/60">
            <span>39 Juhu Beach, Mumbai</span>
            <a href="tel:+912226201811" class="hover:text-[#ff8a2a]">+91 22 2620 1811</a>
            <a href="mailto:reservations@saidwarkaashirwad.example" class="hover:text-[#ff8a2a]">reservations@saidwarkaashirwad.example</a>
            <a routerLink="/booking-search" class="mt-2 inline-flex w-fit bg-[#ff8a2a] px-4 py-3 text-xs font-black uppercase text-black hover:bg-[#ffa051]">Book Online</a>
          </div>
        </div>
      </div>
      <div class="border-t border-white/10 px-5 py-5 text-center text-xs font-bold uppercase text-white/40">
        Copyright 2026 Sai Dwarka Ashirwad. Demo booking UI for Atithi Suite.
      </div>
    </footer>
  `,
})
export class FooterComponent {}
