import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ContactFormComponent } from './contact-form.component';

describe('ContactFormComponent', () => {
  let fixture: ComponentFixture<ContactFormComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ContactFormComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(ContactFormComponent);
    fixture.detectChanges();
  });

  it('shows validation for an invalid enquiry', () => {
    fixture.componentInstance.submit();
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Name is required.');
    expect(text).toContain('Enter a valid email.');
    expect(text).toContain('Phone is required.');
    expect(text).toContain('Message is required.');
  });

  it('shows a success state after valid enquiry data', () => {
    fixture.componentInstance.form.patchValue({
      name: 'Aarav Sharma',
      email: 'aarav@example.com',
      phone: '+919876543210',
      topic: 'Room reservation',
      message: 'Please call me about a suite.',
    });

    fixture.componentInstance.submit();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Thank you.');
  });
});
