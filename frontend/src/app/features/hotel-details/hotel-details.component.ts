import { Component, inject, signal, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { DatePipe } from '@angular/common';
import { StarRatingComponent } from '../../shared/components/star-rating/star-rating.component';
import { RoomCardComponent } from '../../shared/components/room-card/room-card.component';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { HotelService } from '../../core/services/hotel.service';
import { BookingDraftService } from '../../core/services/booking-draft.service';
import { AuthService } from '../../core/auth/auth.service';
import type { HotelDetail } from '../../core/models/hotel.model';
import type { RoomType } from '../../core/models/room.model';
import type { Review } from '../../core/models/review.model';

@Component({
  selector: 'app-hotel-details',
  standalone: true,
  imports: [DatePipe, StarRatingComponent, RoomCardComponent],
  template: `
    @if (loading()) {
      <div class="max-w-4xl mx-auto px-4 py-8 space-y-4">
        <div class="h-64 bg-gray-200 animate-pulse rounded-xl"></div>
        <div class="h-8 bg-gray-200 animate-pulse rounded w-2/3"></div>
        <div class="h-4 bg-gray-200 animate-pulse rounded w-1/3"></div>
      </div>
    } @else if (error()) {
      <div class="max-w-4xl mx-auto px-4 py-16 text-center text-red-500">{{ error() }}</div>
    } @else if (hotel()) {
      <div class="max-w-4xl mx-auto px-4 py-8">
        <img [src]="hotel()!.address.city ? '/assets/hotel-placeholder.jpg' : '/assets/hotel-placeholder.jpg'"
          [alt]="hotel()!.name" class="w-full h-64 object-cover rounded-xl mb-6" />

        <div class="flex items-start justify-between mb-2">
          <h1 class="text-3xl font-bold text-gray-800">{{ hotel()!.name }}</h1>
          <app-star-rating [rating]="hotel()!.starRating" />
        </div>
        <p class="text-gray-500 mb-2">{{ hotel()!.address.addressLine1 }}, {{ hotel()!.address.city }}, {{ hotel()!.address.state }}</p>
        <p class="text-gray-400 text-sm mb-4">
          Check-in: {{ hotel()!.checkInTime }} · Check-out: {{ hotel()!.checkOutTime }}
        </p>
        <p class="text-gray-700 mb-8">{{ hotel()!.description }}</p>

        <!-- Amenities - deferred on idle -->
        @defer (on idle) {
          <div class="mb-8">
            <h2 class="text-xl font-semibold text-gray-800 mb-3">Amenities</h2>
            <div class="flex flex-wrap gap-2">
              @for (amenity of hotel()!.amenities; track amenity) {
                <span class="bg-blue-50 text-primary text-sm px-3 py-1 rounded-full">{{ amenity }}</span>
              }
            </div>
          </div>
        } @placeholder {
          <div class="h-12 bg-gray-100 animate-pulse rounded mb-8"></div>
        }

        <!-- Room Types -->
        <div class="mb-8">
          <h2 class="text-xl font-semibold text-gray-800 mb-3">Available Rooms</h2>
          <div class="space-y-3">
            @for (room of hotel()!.roomTypes; track room.roomTypeId) {
              <app-room-card [room]="room" (bookNow)="onBookNow($event)" />
            } @empty {
              <p class="text-gray-500">No rooms available at this time.</p>
            }
          </div>
        </div>

        <!-- Reviews - deferred on viewport -->
        @defer (on viewport) {
          <div>
            <h2 class="text-xl font-semibold text-gray-800 mb-3">Guest Reviews</h2>
            <div class="space-y-4">
              @for (review of reviews(); track review.reviewId) {
                <div class="bg-gray-50 rounded-lg p-4">
                  <div class="flex items-center gap-2 mb-1">
                    <span class="font-medium text-gray-700">{{ review.customerName }}</span>
                    <app-star-rating [rating]="review.rating" />
                  </div>
                  <p class="text-gray-600 text-sm">{{ review.comment }}</p>
                  <p class="text-gray-400 text-xs mt-1">{{ review.createdAt | date:'dd MMM yyyy' }}</p>
                </div>
              } @empty {
                <p class="text-gray-500 text-sm">No reviews yet. Be the first to review!</p>
              }
            </div>
          </div>
        } @placeholder {
          <div class="h-32 bg-gray-100 animate-pulse rounded"></div>
        } @error {
          <p class="text-red-400 text-sm">Unable to load reviews. <button class="underline" (click)="loadReviews()">Retry</button></p>
        }
      </div>
    }
  `,
})
export class HotelDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly hotelService = inject(HotelService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly auth = inject(AuthService);

  readonly hotel = signal<HotelDetail | null>(null);
  readonly reviews = signal<Review[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id')!;
    this.hotelService.getHotel(id).subscribe({
      next: h => { this.hotel.set(h); this.reviews.set(h.reviews ?? []); this.loading.set(false); },
      error: () => { this.error.set('Hotel not found.'); this.loading.set(false); },
    });
  }

  loadReviews() {
    const id = this.hotel()?.hotelId;
    if (!id) return;
    this.hotelService.getReviews(id).subscribe({
      next: res => this.reviews.set(res.items),
    });
  }

  onBookNow(room: RoomType) {
    const h = this.hotel();
    if (!h) return;
    const params = this.route.snapshot.queryParamMap;
    this.bookingDraft.set({
      hotelId: h.hotelId,
      hotelName: h.name,
      roomTypeId: room.roomTypeId,
      roomTypeName: room.name,
      checkIn: params.get('checkIn') ?? '',
      checkOut: params.get('checkOut') ?? '',
      guestCount: Number(params.get('guestCount') ?? 1),
      basePricePerNight: room.basePricePerNight,
    });
    if (!this.auth.isAuthenticated()) {
      this.router.navigate(['/auth/login'], { queryParams: { returnUrl: '/bookings/new' } });
    } else {
      this.router.navigate(['/bookings/new']);
    }
  }
}
