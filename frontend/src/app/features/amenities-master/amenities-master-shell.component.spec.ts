import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { AmenitiesMasterShellComponent } from './amenities-master-shell.component';

@Component({
  standalone: true,
  template: '',
})
class BlankRouteComponent {}

describe('AmenitiesMasterShellComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AmenitiesMasterShellComponent],
      providers: [
        provideRouter([
          { path: 'admin/amenities-master/categories', component: BlankRouteComponent },
          { path: 'admin/amenities-master/amenities', component: BlankRouteComponent },
          { path: 'admin/amenities-master/hotel-amenities', component: BlankRouteComponent },
          { path: 'admin/amenities-master/room-type-amenities', component: BlankRouteComponent },
          { path: 'admin/amenities-master/room-amenities', component: BlankRouteComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('projects amenities tabs into the shared shell tab strip', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const fixture = TestBed.createComponent(AmenitiesMasterShellComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.amenities-master-tabs')).toBeNull();
    expect(shellTabStrip.tabs().map(item => item.label)).toEqual([
      'Amenity Categories',
      'Amenities',
      'Hotel Amenities',
      'Room Type Amenities',
      'Room Amenities',
    ]);
  });

  it('marks the current amenities route active in the top strip', async () => {
    const router = TestBed.inject(Router);
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    await router.navigateByUrl('/admin/amenities-master/room-amenities');

    const fixture = TestBed.createComponent(AmenitiesMasterShellComponent);
    fixture.detectChanges();

    expect(shellTabStrip.tabs().find(item => item.label === 'Room Amenities')?.active).toBe(true);
  });
});
