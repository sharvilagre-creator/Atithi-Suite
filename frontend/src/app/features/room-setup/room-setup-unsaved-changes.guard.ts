import { CanDeactivateFn } from '@angular/router';

export interface HasRoomSetupUnsavedChanges {
  hasUnsavedChanges(): boolean;
}

export const roomSetupUnsavedChangesGuard: CanDeactivateFn<HasRoomSetupUnsavedChanges> = component =>
  !component.hasUnsavedChanges() || confirm('Discard unsaved room setup changes?');
