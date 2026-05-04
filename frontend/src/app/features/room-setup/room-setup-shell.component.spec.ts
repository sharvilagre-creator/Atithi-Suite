import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RoomSetupShellComponent } from './room-setup-shell.component';

describe('RoomSetupShellComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [RoomSetupShellComponent],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('renders the required tab sequence', () => {
    const fixture = TestBed.createComponent(RoomSetupShellComponent);
    fixture.detectChanges();

    const labels = Array.from(fixture.nativeElement.querySelectorAll('.room-setup-tabs a')).map(
      item => (item as HTMLElement).textContent?.trim()
    );

    expect(labels).toEqual([
      '1. Bed Type Master',
      '2. Room View Type Master',
      '3. Floor Master',
      '4. Room Type Master',
      '5. Room Master',
      '6. Bulk Room Creation',
      '7. Room Status Update',
      '8. Room Photo Upload',
    ]);
  });
});
