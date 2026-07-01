import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideRouter } from '@angular/router';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';
import { RoomSetupShellComponent } from './room-setup-shell.component';

@Component({
  standalone: true,
  template: '',
})
class BlankRouteComponent {}

describe('RoomSetupShellComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RoomSetupShellComponent],
      providers: [
        provideRouter([
          { path: 'admin/property/rooms/bed-types', component: BlankRouteComponent },
          { path: 'admin/property/rooms/room-types', component: BlankRouteComponent },
          { path: 'admin/property/rooms/bulk-create', component: BlankRouteComponent },
          { path: 'admin/property/rooms/import', component: BlankRouteComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('renders the required tab sequence', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const fixture = TestBed.createComponent(RoomSetupShellComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-tabs')).toBeNull();

    const labels = shellTabStrip.tabs().map(item => item.label);

    expect(labels).toEqual([
      '1. Room Type Master',
      '2. Bed Type Master',
      '3. Room View Type Master',
      '4. Room Master',
      '5. Bulk Room Creation',
      '6. Room Import',
      '7. Room Status Update',
      '8. Room Photo Upload',
      '9. Room Amenities',
      '10. Room Reports',
      '11. Room Status History',
    ]);
  });

  it('does not render Floor Master because Floors live under Property Setup', () => {
    const shellTabStrip = TestBed.inject(ShellTabStripService);
    const fixture = TestBed.createComponent(RoomSetupShellComponent);
    fixture.detectChanges();

    const labels = shellTabStrip.tabs().map(item => item.label);

    expect(labels).not.toContain('3. Floor Master');
  });

  it('uses the active Room Setup menu item as the page title', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(RoomSetupShellComponent);

    await fixture.ngZone?.run(() => router.navigateByUrl('/admin/property/rooms/room-types'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-title-row h3').textContent.trim()).toBe('Room Types');
  });

  it('falls back to the active tab name for room setup forms without left-menu entries', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(RoomSetupShellComponent);

    await fixture.ngZone?.run(() => router.navigateByUrl('/admin/property/rooms/bulk-create'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-title-row h3').textContent.trim()).toBe('Bulk Room Creation');
  });
});
