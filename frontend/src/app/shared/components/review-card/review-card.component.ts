import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import type { Review } from '../../../core/models/review.model';
import { StarRatingComponent } from '../star-rating/star-rating.component';

@Component({
  selector: 'app-review-card',
  standalone: true,
  imports: [DatePipe, StarRatingComponent],
  template: `
    <article class="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <div class="flex items-start justify-between gap-3">
        <div>
          <h3 class="font-bold text-slate-950">{{ review().customerName }}</h3>
          <p class="text-xs font-medium text-slate-500">{{ review().createdAt | date:'dd MMM yyyy' }}</p>
        </div>
        <app-star-rating [rating]="review().rating" />
      </div>
      <p class="mt-3 text-sm leading-6 text-slate-600">{{ review().comment }}</p>
    </article>
  `,
})
export class ReviewCardComponent {
  readonly review = input.required<Review>();
}
