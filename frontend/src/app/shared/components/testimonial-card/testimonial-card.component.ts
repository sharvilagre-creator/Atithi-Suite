import { Component, input } from '@angular/core';
import type { Review } from '../../../core/models/customer-hotel.model';

@Component({
  selector: 'app-testimonial-card',
  standalone: true,
  template: `
    <article class="border border-[#eadfd4] bg-white p-6 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
      <div class="flex gap-1 text-[#ff8a2a]" aria-label="Rating">
        @for (star of stars; track star) {
          <span>{{ star <= review().rating ? '*' : '-' }}</span>
        }
      </div>
      <h3 class="mt-5 text-xl font-black text-[#1d1a17]">{{ review().title }}</h3>
      <p class="mt-3 text-sm leading-7 text-[#62574f]">{{ review().comment }}</p>
      <div class="mt-6 border-t border-[#eadfd4] pt-4">
        <p class="font-black text-[#1d1a17]">{{ review().name }}</p>
        <p class="mt-1 text-xs font-bold uppercase text-[#7a6f67]">{{ review().city }} - {{ review().stayDate }}</p>
      </div>
    </article>
  `,
})
export class TestimonialCardComponent {
  readonly review = input.required<Review>();
  readonly stars = [1, 2, 3, 4, 5];
}
