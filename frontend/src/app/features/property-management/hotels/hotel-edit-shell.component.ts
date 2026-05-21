import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '../../../shared/pipes/translate.pipe';

@Component({
  selector: 'app-hotel-edit-shell',
  standalone: true,
  imports: [RouterLink, TranslatePipe],
  template: `
    <section class="legacy-master-screen">
      <header class="legacy-client-title-row">
        <h3>{{ 'hotelWizard.editHotel' | t }}</h3>
        <a routerLink="../../">{{ 'hotelWizard.back' | t }}</a>
      </header>
      <p class="legacy-empty-state">{{ 'hotelWizard.advancedEditMessage' | t }}</p>
    </section>
  `,
})
export class HotelEditShellComponent {}
