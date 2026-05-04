import { Component, forwardRef, signal } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

@Component({
  selector: 'app-star-rating-input',
  standalone: true,
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => StarRatingInputComponent),
      multi: true,
    },
  ],
  template: `
    <div class="flex gap-1" [attr.aria-label]="'Rate ' + value() + ' of 5 stars'">
      @for (star of [1,2,3,4,5]; track star) {
        <button type="button"
          (click)="select(star)"
          (mouseenter)="hovered.set(star)"
          (mouseleave)="hovered.set(0)"
          class="text-2xl leading-none transition-colors focus:outline-none"
          [class]="(hovered() || value()) >= star ? 'text-accent' : 'text-gray-300'"
          [attr.aria-label]="star + ' star'">
          ★
        </button>
      }
    </div>
  `,
})
export class StarRatingInputComponent implements ControlValueAccessor {
  readonly value = signal(0);
  readonly hovered = signal(0);
  private onChange: (v: number) => void = () => {};
  private onTouched: () => void = () => {};

  select(star: number) {
    this.value.set(star);
    this.onChange(star);
    this.onTouched();
  }

  writeValue(v: number) { this.value.set(v ?? 0); }
  registerOnChange(fn: (v: number) => void) { this.onChange = fn; }
  registerOnTouched(fn: () => void) { this.onTouched = fn; }
  setDisabledState() {}
}
