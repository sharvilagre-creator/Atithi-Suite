import { Component } from '@angular/core';
import { AmenityAssignmentScreenComponent } from '../shared/amenity-assignment-screen.component';

@Component({
  selector: 'app-room-type-amenity-list',
  standalone: true,
  imports: [AmenityAssignmentScreenComponent],
  template: `<app-amenity-assignment-screen mode="roomType" />`,
})
export class RoomTypeAmenityListComponent {}
