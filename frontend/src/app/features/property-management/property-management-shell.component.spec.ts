import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { provideRouter } from '@angular/router';
import { PropertyManagementShellComponent } from './property-management-shell.component';

@Component({
  standalone: true,
  template: '',
})
class BlankRouteComponent {}

describe('PropertyManagementShellComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [PropertyManagementShellComponent],
      providers: [
        provideRouter([
          { path: 'admin/property/hotels', component: BlankRouteComponent },
          { path: 'admin/property/hotels/floors', component: BlankRouteComponent },
          { path: 'owner/property/hotels/view-buildings', component: BlankRouteComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('does not render property management route tabs', () => {
    const fixture = TestBed.createComponent(PropertyManagementShellComponent);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-tabs')).toBeNull();
  });

  it('uses the active Property Setup menu item as the page title', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(PropertyManagementShellComponent);

    await fixture.ngZone?.run(() => router.navigateByUrl('/admin/property/hotels/floors'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-title-row h3').textContent.trim()).toBe('Floors');
  });

  it('updates the title for other property forms too', async () => {
    const router = TestBed.inject(Router);
    const fixture = TestBed.createComponent(PropertyManagementShellComponent);

    await fixture.ngZone?.run(() => router.navigateByUrl('/owner/property/hotels/view-buildings'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.room-setup-title-row h3').textContent.trim()).toBe('Buildings / Wings');
  });
});
