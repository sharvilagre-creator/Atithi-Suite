import { FormGroup } from '@angular/forms';
import type { ApiError } from '../../core/models/api.model';

export function apiErrorMessage(error: unknown, fallback = 'Something went wrong.'): string {
  const payload = (error as { error?: Partial<ApiError> | { message?: string } })?.error;
  if (payload && 'message' in payload && payload.message) return payload.message;
  return fallback;
}

export function applyApiFieldErrors(form: FormGroup, error: unknown) {
  const payload = (error as { error?: ApiError })?.error;
  if (!payload?.errors) return;

  Object.entries(payload.errors).forEach(([field, messages]) => {
    const control = form.get(toCamelCase(field));
    if (control) {
      control.setErrors({ api: messages.join(' ') });
      control.markAsTouched();
    }
  });
}

function toCamelCase(value: string): string {
  return value.length === 0 ? value : `${value[0].toLowerCase()}${value.slice(1)}`;
}
