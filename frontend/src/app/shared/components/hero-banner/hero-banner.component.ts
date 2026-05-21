import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Hotel } from '../../../core/models/customer-hotel.model';
import { LocationSelectorComponent } from '../location-selector/location-selector.component';

@Component({
  selector: 'app-hero-banner',
  standalone: true,
  imports: [RouterLink, LocationSelectorComponent],
  template: `
    <section class="relative isolate min-h-[calc(100svh-64px)] overflow-hidden bg-[#090807] text-white 2xl:min-h-screen">
      <img
        [src]="hotel().heroImageUrl"
        [alt]="hotel().name"
        class="absolute inset-0 h-full w-full scale-105 object-cover opacity-90"
      />
      <div class="absolute inset-0 bg-[linear-gradient(90deg,rgba(0,0,0,.72),rgba(0,0,0,.24),rgba(0,0,0,.68))]"></div>
      <div class="absolute inset-0 bg-[radial-gradient(circle_at_center,rgba(0,0,0,.1),rgba(0,0,0,.55)_82%)]"></div>
      <div class="absolute inset-x-0 bottom-0 h-52 bg-gradient-to-t from-[#090807] to-transparent"></div>

      <div class="relative mx-auto flex min-h-[calc(100svh-64px)] max-w-[1500px] flex-col justify-center px-5 pb-16 pt-32 sm:px-8 lg:px-10 2xl:min-h-screen 2xl:pt-36">
        <div class="mx-auto max-w-5xl text-center">
          <app-location-selector
            [locations]="hotel().locations"
            [selected]="selectedLocation()"
            (selectedChange)="selectedLocationChange.emit($event)"
          />
          <p class="mt-7 text-sm font-bold uppercase text-[#ffb06a]">{{ hotel().location }}</p>
          <h1 class="mx-auto mt-4 max-w-5xl text-balance text-5xl font-black uppercase leading-[0.9] sm:text-6xl xl:text-[4.65rem] 2xl:text-8xl">
            {{ hotel().logoText }}
          </h1>
          <p class="mx-auto mt-4 max-w-2xl text-balance text-xl font-medium leading-8 text-white/90 sm:text-2xl">
            {{ hotel().tagline }}
          </p>
          <div class="mt-7 flex flex-col items-center justify-center gap-4 sm:flex-row 2xl:mt-9">
            <a
              routerLink="/booking-search"
              class="inline-flex min-h-12 items-center justify-center bg-[#ff8a2a] px-7 text-sm font-black uppercase text-black shadow-[0_18px_50px_rgba(255,138,42,.28)] transition hover:-translate-y-1 hover:bg-[#ffa051]"
            >
              Book Online
            </a>
            <a
              routerLink="/accommodation"
              class="inline-flex min-h-12 items-center justify-center border border-white/30 px-7 text-sm font-black uppercase text-white transition hover:-translate-y-1 hover:border-white hover:bg-white/10"
            >
              View Rooms
            </a>
          </div>
        </div>

        <a
          href="#welcome"
          aria-label="Scroll to welcome section"
          class="absolute bottom-8 left-1/2 grid -translate-x-1/2 place-items-center gap-2 text-xs font-black uppercase text-white/70 [@media(max-height:720px)]:hidden"
        >
          <span>Scroll</span>
          <span class="h-10 w-px animate-pulse bg-[#ff8a2a]"></span>
        </a>
      </div>
    </section>
  `,
})
export class HeroBannerComponent {
  readonly hotel = input.required<Hotel>();
  readonly selectedLocation = input('Mumbai');
  readonly selectedLocationChange = output<string>();
}
