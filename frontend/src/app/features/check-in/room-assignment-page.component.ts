import { Component } from '@angular/core';
import { FrontOfficeArrivalsPageComponent } from './front-office-arrivals-page.component';

@Component({
  selector: 'app-room-assignment-page',
  standalone: true,
  imports: [FrontOfficeArrivalsPageComponent],
  template: `<app-front-office-arrivals-page />`,
  styles: [`
    :host {
      display: block;
      width: 100%;
      height: 100%;
      min-width: 0;
      min-height: 0;
    }
  `],
})
export class RoomAssignmentPageComponent {}
