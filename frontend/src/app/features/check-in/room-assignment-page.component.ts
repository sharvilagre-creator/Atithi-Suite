import { Component } from '@angular/core';
import { FrontOfficeArrivalsPageComponent } from './front-office-arrivals-page.component';

@Component({
  selector: 'app-room-assignment-page',
  standalone: true,
  imports: [FrontOfficeArrivalsPageComponent],
  template: `<app-front-office-arrivals-page />`,
})
export class RoomAssignmentPageComponent {}
