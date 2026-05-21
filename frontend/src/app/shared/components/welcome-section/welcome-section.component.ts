import { Component, input } from '@angular/core';
import type { Hotel } from '../../../core/models/customer-hotel.model';

@Component({
  selector: 'app-welcome-section',
  standalone: true,
  template: `
    <section id="welcome" class="bg-[#f7f3ee] py-20 text-[#1d1a17] sm:py-24">
      <div class="mx-auto grid max-w-[1420px] gap-10 px-5 sm:px-8 lg:grid-cols-[.9fr_1.1fr] lg:px-10">
        <div>
          <p class="text-sm font-black uppercase text-[#ff8a2a]">Welcome</p>
          <h2 class="mt-4 text-5xl font-black uppercase leading-none sm:text-7xl lg:text-8xl">Welcome</h2>
          <div class="mt-8 h-1 w-24 bg-[#ff8a2a]"></div>
        </div>
        <div class="max-w-3xl">
          <p class="text-sm font-black uppercase text-[#73685e]">{{ hotel().name }}</p>
          <h3 class="mt-3 text-3xl font-black uppercase leading-tight sm:text-5xl">Juhu, Mumbai</h3>
          <p class="mt-6 text-lg leading-8 text-[#4b4038]">{{ hotel().description }}</p>
          <div class="mt-8 grid gap-4 sm:grid-cols-3">
            <div class="border-l-2 border-[#ff8a2a] pl-4">
              <p class="text-3xl font-black">{{ hotel().established }}</p>
              <p class="mt-1 text-sm font-bold text-[#6f655d]">Beachfront legacy</p>
            </div>
            <div class="border-l-2 border-[#ff8a2a] pl-4">
              <p class="text-3xl font-black">20 min</p>
              <p class="mt-1 text-sm font-bold text-[#6f655d]">From the airport</p>
            </div>
            <div class="border-l-2 border-[#ff8a2a] pl-4">
              <p class="text-3xl font-black">24 hr</p>
              <p class="mt-1 text-sm font-bold text-[#6f655d]">Dining and care</p>
            </div>
          </div>
        </div>
      </div>
    </section>
  `,
})
export class WelcomeSectionComponent {
  readonly hotel = input.required<Hotel>();
}
