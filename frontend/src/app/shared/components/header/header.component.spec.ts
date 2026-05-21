import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { HeaderComponent } from './header.component';

describe('HeaderComponent', () => {
  let fixture: ComponentFixture<HeaderComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HeaderComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(HeaderComponent);
    fixture.detectChanges();
  });

  it('renders the public hotel brand and booking CTA', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Sai Dwarka Ashirwad');
    expect(text).toContain('Book Online');
  });

  it('opens the mobile menu with required public links', () => {
    fixture.componentInstance.menuOpen.set(true);
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Accommodation');
    expect(text).toContain('Food & Beverage');
    expect(text).toContain('Plan a Wedding');
    expect(text).toContain('Contact');
  });
});
