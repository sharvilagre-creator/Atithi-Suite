import { Injectable, signal } from '@angular/core';
import type { BookingDraft } from '../models/booking.model';

@Injectable({ providedIn: 'root' })
export class BookingDraftService {
  readonly draft = signal<BookingDraft | null>(null);

  set(draft: BookingDraft) {
    this.draft.set(draft);
  }

  clear() {
    this.draft.set(null);
  }
}
