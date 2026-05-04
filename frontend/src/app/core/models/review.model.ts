export type Rating = 1 | 2 | 3 | 4 | 5;

export interface Review {
  reviewId: string;
  bookingId: string;
  customerId: string;
  customerName: string;
  rating: Rating;
  comment: string;
  createdAt: string;
}

export interface CreateReviewRequest {
  bookingId: string;
  hotelId: string;
  rating: Rating;
  comment: string;
}
