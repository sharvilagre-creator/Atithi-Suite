import { Injectable } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class SourceChannelUnsavedChangesService {
  private dirty = false;

  setDirty(value: boolean) {
    this.dirty = value;
  }

  hasUnsavedChanges() {
    return this.dirty;
  }

  clear() {
    this.dirty = false;
  }

  confirmDiscard(message = 'Discard unsaved source/channel changes?') {
    return !this.dirty || window.confirm(message);
  }
}
