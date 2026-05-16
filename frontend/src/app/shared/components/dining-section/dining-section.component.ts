import { Component, input } from '@angular/core';
import type { DiningVenue } from '../../../core/models/customer-hotel.model';

@Component({
  selector: 'app-dining-section',
  standalone: true,
  template: `
    <section id="dining" class="bg-[#15110e] py-20 text-white sm:py-24">
      <div class="mx-auto max-w-[1420px] px-5 sm:px-8 lg:px-10">
        <div class="mb-10 max-w-3xl">
          <p class="text-sm font-black uppercase text-[#ff8a2a]">Food & Beverage</p>
          <h2 class="mt-3 text-4xl font-black uppercase leading-tight sm:text-6xl">Dining with a sea-breeze rhythm</h2>
        </div>

        <div class="grid gap-6 lg:grid-cols-2">
          @for (venue of venues(); track venue.id) {
            <article class="group grid overflow-hidden border border-white/10 bg-white/[.04] md:grid-cols-[1fr_.9fr]">
              <div class="relative min-h-72 overflow-hidden">
                <img [src]="venue.imageUrl" [alt]="venue.title" class="absolute inset-0 h-full w-full object-cover transition duration-500 group-hover:scale-105" />
                <div class="absolute inset-0 bg-gradient-to-t from-black/65 to-transparent"></div>
              </div>
              <div class="grid content-center p-7">
                <p class="text-sm font-black uppercase text-[#ff8a2a]">{{ venue.subtitle }}</p>
                <h3 class="mt-3 text-3xl font-black uppercase">{{ venue.title }}</h3>
                <p class="mt-4 text-sm leading-7 text-white/70">{{ venue.description }}</p>
                <p class="mt-6 border-t border-white/10 pt-4 text-sm font-bold text-white/90">{{ venue.hours }}</p>
              </div>
            </article>
          }
        </div>
      </div>
    </section>
  `,
})
export class DiningSectionComponent {
  readonly venues = input.required<DiningVenue[]>();
}
