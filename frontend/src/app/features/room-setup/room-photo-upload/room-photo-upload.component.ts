import { Component, inject } from '@angular/core';
import { TranslationService } from '../../../core/services/translation.service';

@Component({
  selector: 'app-room-photo-upload',
  standalone: true,
  template: `<section class="room-setup-section"><h4>{{ title() }}</h4></section>`,
})
export class RoomPhotoUploadComponent {
  private readonly translations = inject(TranslationService);

  title() {
    return this.translations.translateOrDefault('roomSetup.roomPhotoUpload', 'Room Photo Upload');
  }
}
