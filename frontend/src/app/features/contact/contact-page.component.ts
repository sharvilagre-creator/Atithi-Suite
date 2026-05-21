import { Component, inject, signal } from '@angular/core';
import type { Hotel } from '../../core/models/customer-hotel.model';
import { LuxuryHotelService } from '../../core/services/luxury-hotel.service';
import { ContactFormComponent } from '../../shared/components/contact-form/contact-form.component';

@Component({
  selector: 'app-contact-page',
  standalone: true,
  imports: [ContactFormComponent],
  template: `
    <section class="bg-[#15110e] px-5 pb-16 pt-32 text-white sm:px-8 lg:px-10 lg:pt-40">
      <div class="mx-auto max-w-[1420px]">
        <p class="text-sm font-black uppercase text-[#ff8a2a]">Contact</p>
        <h1 class="mt-3 max-w-4xl text-4xl font-black uppercase leading-tight sm:text-6xl">Speak with reservations</h1>
      </div>
    </section>

    <section class="bg-[#f7f3ee] px-5 py-16 sm:px-8 lg:px-10">
      <div class="mx-auto grid max-w-[1420px] gap-8 lg:grid-cols-[.85fr_1.15fr]">
        <aside class="grid gap-6">
          <div class="border border-[#eadfd4] bg-white p-6 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
            <h2 class="text-2xl font-black uppercase text-[#1d1a17]">{{ hotel()?.name || 'Sai Dwarka Ashirwad' }}</h2>
            <div class="mt-5 grid gap-4 text-sm leading-7 text-[#62574f]">
              <p><strong>Address:</strong> {{ hotel()?.address }}</p>
              <p><strong>Phone:</strong> {{ hotel()?.phone }}</p>
              <p><strong>Email:</strong> {{ hotel()?.email }}</p>
            </div>
          </div>

          <div class="grid min-h-80 place-items-center border border-dashed border-[#d9cec2] bg-[#fbf8f4] p-6 text-center">
            <div>
              <p class="text-sm font-black uppercase text-[#ff8a2a]">Map placeholder</p>
              <h3 class="mt-2 text-2xl font-black uppercase text-[#1d1a17]">Juhu Beach, Mumbai</h3>
              <p class="mt-3 text-sm leading-7 text-[#62574f]">Embedded map integration can be added here when backend/location services are connected.</p>
            </div>
          </div>
        </aside>

        <app-contact-form />
      </div>
    </section>
  `,
})
export class ContactPageComponent {
  private readonly hotelService = inject(LuxuryHotelService);
  readonly hotel = signal<Hotel | null>(null);

  constructor() {
    this.hotelService.getHotel().subscribe(item => this.hotel.set(item));
  }
}
