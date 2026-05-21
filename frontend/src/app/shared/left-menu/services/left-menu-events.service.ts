import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';
import type { LeftMenuItem, LeftMenuSelectionEvent, LeftMenuToggleEvent } from '../models/menu-item.model';

export type LeftMenuEvent =
  | { readonly type: 'configured'; readonly items: readonly LeftMenuItem[] }
  | { readonly type: 'opened'; readonly open: boolean }
  | { readonly type: 'expanded'; readonly expanded: boolean }
  | { readonly type: 'item-selected'; readonly event: LeftMenuSelectionEvent }
  | { readonly type: 'item-toggled'; readonly event: LeftMenuToggleEvent }
  | { readonly type: 'focus-changed'; readonly itemId: string };

@Injectable({ providedIn: 'root' })
export class LeftMenuEventsService {
  private readonly eventSubject = new Subject<LeftMenuEvent>();

  readonly events$ = this.eventSubject.asObservable();

  emit(event: LeftMenuEvent): void {
    this.eventSubject.next(event);
  }
}
