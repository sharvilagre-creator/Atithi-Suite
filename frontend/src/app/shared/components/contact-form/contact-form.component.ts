import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

@Component({
  selector: 'app-contact-form',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="submit()" class="grid gap-4 border border-[#eadfd4] bg-white p-6 shadow-[0_18px_50px_rgba(32,22,16,.08)]">
      <div class="grid gap-4 sm:grid-cols-2">
        <label class="grid gap-2">
          <span class="text-xs font-black uppercase text-[#73685e]">Name</span>
          <input formControlName="name" type="text" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]" />
          @if (form.controls.name.invalid && form.controls.name.touched) {
            <span class="text-xs font-bold text-red-700">Name is required.</span>
          }
        </label>
        <label class="grid gap-2">
          <span class="text-xs font-black uppercase text-[#73685e]">Email</span>
          <input formControlName="email" type="email" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]" />
          @if (form.controls.email.invalid && form.controls.email.touched) {
            <span class="text-xs font-bold text-red-700">Enter a valid email.</span>
          }
        </label>
      </div>

      <div class="grid gap-4 sm:grid-cols-2">
        <label class="grid gap-2">
          <span class="text-xs font-black uppercase text-[#73685e]">Phone</span>
          <input formControlName="phone" type="tel" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]" />
          @if (form.controls.phone.invalid && form.controls.phone.touched) {
            <span class="text-xs font-bold text-red-700">Phone is required.</span>
          }
        </label>
        <label class="grid gap-2">
          <span class="text-xs font-black uppercase text-[#73685e]">Topic</span>
          <select formControlName="topic" class="h-12 border border-[#d9cec2] bg-[#fbf8f4] px-3 outline-none focus:border-[#ff8a2a]">
            <option>Room reservation</option>
            <option>Wedding enquiry</option>
            <option>Banquet enquiry</option>
            <option>Dining reservation</option>
          </select>
        </label>
      </div>

      <label class="grid gap-2">
        <span class="text-xs font-black uppercase text-[#73685e]">Message</span>
        <textarea formControlName="message" rows="5" class="border border-[#d9cec2] bg-[#fbf8f4] px-3 py-3 outline-none focus:border-[#ff8a2a]"></textarea>
        @if (form.controls.message.invalid && form.controls.message.touched) {
          <span class="text-xs font-bold text-red-700">Message is required.</span>
        }
      </label>

      @if (sent()) {
        <p class="bg-[#f2fbf2] px-4 py-3 text-sm font-bold text-green-800">Thank you. Our reservation team will contact you shortly.</p>
      }

      <button type="submit" class="h-12 bg-[#ff8a2a] px-6 text-sm font-black uppercase text-black transition hover:bg-[#ffa051]">
        Send Enquiry
      </button>
    </form>
  `,
})
export class ContactFormComponent {
  private readonly fb = inject(FormBuilder);
  readonly sent = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phone: ['', Validators.required],
    topic: ['Room reservation', Validators.required],
    message: ['', Validators.required],
  });

  submit() {
    this.sent.set(false);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.sent.set(true);
    this.form.reset({
      name: '',
      email: '',
      phone: '',
      topic: 'Room reservation',
      message: '',
    });
  }
}
