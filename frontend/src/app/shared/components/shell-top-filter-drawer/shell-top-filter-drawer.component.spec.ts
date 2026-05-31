import { TestBed } from '@angular/core/testing';
import { ShellTopFilterDrawerComponent } from './shell-top-filter-drawer.component';
import { ShellTopFilterDrawerService } from './shell-top-filter-drawer.service';

describe('ShellTopFilterDrawerComponent', () => {
  it('renders screen registered fields and applies dynamic values', async () => {
    await TestBed.configureTestingModule({
      imports: [ShellTopFilterDrawerComponent],
    }).compileComponents();

    const service = TestBed.inject(ShellTopFilterDrawerService);
    const apply = vi.fn();
    service.register({
      screenId: 'booking-planner',
      title: 'Booking Planner Filters',
      fields: [
        {
          id: 'hotelId',
          label: 'Hotel',
          type: 'select',
          options: [
            { label: 'Select Hotel', value: '' },
            { label: 'Sunshine Grand Hotel', value: 'hotel-1' },
          ],
          defaultValue: 'hotel-1',
        },
        {
          id: 'search',
          label: 'Search',
          type: 'search',
          placeholder: 'Booking, guest, mobile',
        },
      ],
      apply,
    });

    const fixture = TestBed.createComponent(ShellTopFilterDrawerComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const fields = fixture.nativeElement.querySelectorAll('.top-filter-drawer__field');
    const hotel = fixture.nativeElement.querySelector('#top-filter-drawer-hotelId') as HTMLSelectElement;

    expect(fixture.nativeElement.textContent).toContain('Booking Planner Filters');
    expect(fields).toHaveLength(2);
    expect(hotel.value).toBe('hotel-1');

    hotel.value = '';
    hotel.dispatchEvent(new Event('change'));
    fixture.componentInstance.applyFilters();

    expect(apply).toHaveBeenCalledWith({ hotelId: '', search: '' });
  });
});
