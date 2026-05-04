import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-hotel-edit-shell',
  standalone: true,
  imports: [RouterLink],
  template: `
    <section class="legacy-master-screen">
      <header class="legacy-client-title-row">
        <h3>Edit Hotel</h3>
        <a routerLink="../../">Back</a>
      </header>
      <p class="legacy-empty-state">Advanced hotel edit sections will save tab-wise after hotel creation.</p>
    </section>
  `,
})
export class HotelEditShellComponent {}
