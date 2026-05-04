import { Component, input } from '@angular/core';

@Component({
  selector: 'app-amenity-empty-state',
  standalone: true,
  template: `
    <section class="amenity-empty-state" role="status">
      <h3>{{ title() }}</h3>
      <p>{{ message() }}</p>
    </section>
  `,
  styles: [
    `
      .amenity-empty-state {
        display: grid;
        gap: 8px;
        padding: 28px 18px;
        border: 0;
        background: #fff;
        color: #4f4f4f;
        text-align: center;
        font-family: Raleway, Arial, sans-serif;
      }

      .amenity-empty-state h3 {
        margin: 0;
        color: #111827;
        font-size: 15px;
        font-weight: 700;
      }

      .amenity-empty-state p {
        margin: 0;
        font-size: 13px;
      }
    `,
  ],
})
export class AmenityEmptyStateComponent {
  readonly title = input('No records found');
  readonly message = input('Adjust the search or add a new record.');
}
