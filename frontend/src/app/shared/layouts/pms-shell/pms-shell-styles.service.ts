import { DOCUMENT } from '@angular/common';
import { Injectable, inject } from '@angular/core';

const PMS_SHELL_STYLESHEET_ID = 'atithi-pms-shell-stylesheet';
const PMS_SHELL_STYLESHEET_HREF = '/assets/hotelerp/css/pms-shell-global.css';

@Injectable({ providedIn: 'root' })
export class PmsShellStylesService {
  private readonly document = inject(DOCUMENT);

  ensureLoaded() {
    if (this.document.getElementById(PMS_SHELL_STYLESHEET_ID)) {
      return;
    }

    const link = this.document.createElement('link');
    link.id = PMS_SHELL_STYLESHEET_ID;
    link.rel = 'stylesheet';
    link.href = PMS_SHELL_STYLESHEET_HREF;

    this.document.head.appendChild(link);
  }
}
