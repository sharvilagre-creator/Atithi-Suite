import { Component } from '@angular/core';
import { AmenityAssignmentScreenComponent } from '../../amenities-master/shared/amenity-assignment-screen.component';

@Component({
  selector: 'app-room-amenity-mapping',
  standalone: true,
  imports: [AmenityAssignmentScreenComponent],
  template: `<app-amenity-assignment-screen mode="room" />`,
})
export class RoomAmenityMappingComponent {}
