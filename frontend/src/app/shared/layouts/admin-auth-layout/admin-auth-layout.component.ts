import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-admin-auth-layout',
  standalone: true,
  imports: [RouterOutlet],
  styleUrls: ['./admin-auth-layout.component.css'],
  template: `
    <section class="legacy-login-page">
      <main class="legacy-login-shell">
        <section class="legacy-login-visual" aria-hidden="true">
          <img class="login-bg-img" src="/assets/brand/atithi-front-desk.png" alt="" />
        </section>
        <section class="legacy-login-divider" aria-hidden="true"></section>
        <section class="legacy-login-panel">
          <header class="legacy-login-brand">
            <img class="legacy-login-logo" src="/assets/brand/atithi-logo-hz.png" alt="Atithi Suite" />
          </header>
          <router-outlet />
          <footer class="legacy-login-footer">
            Copyright &copy; 2026 Atithi Suite. All rights reserved.
          </footer>
        </section>
      </main>
    </section>
  `,
})
export class AdminAuthLayoutComponent {}
