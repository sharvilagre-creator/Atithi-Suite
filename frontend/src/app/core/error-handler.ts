import { ErrorHandler, Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';

@Injectable()
export class AppErrorHandler implements ErrorHandler {
  private readonly router = inject(Router);

  handleError(error: unknown): void {
    const err = error as { status?: number; message?: string };
    if (err?.status === 404) {
      this.router.navigate(['/not-found']);
      return;
    }
    // Log to console in non-production; in production a logging service would be injected
    console.error('[AppErrorHandler]', error);
  }
}
