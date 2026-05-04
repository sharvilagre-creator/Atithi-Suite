import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-owner-layout',
  standalone: true,
  imports: [RouterLink, RouterOutlet],
  template: `
    <section class="hotel-erp-page">
      <section class="container">
        <header class="mainHeader fullwidth">
          <img class="logo" src="/assets/brand/atithi-logo-hz.png" alt="Atithi Suite" />
        </header>
        <section class="fullwidth bodyContainer">
          <section class="blueHeading-bg">
            <h3>Welcome {{ auth.currentUser()?.email || auth.currentUser()?.name || 'owner' }}</h3>
            <section class="floatRight">
              <button type="button" class="logout-btn" (click)="logout()">Logout</button>
              <span class="setting-btn">&nbsp;</span>
            </section>
          </section>
          <section class="fullwidth mainTable-container">
            <section class="mainTable-left">
              <section class="leftPanel-wrapper" [class.nav-open]="navOpen()">
                <button
                  type="button"
                  class="legacy-menu-toggle"
                  (click)="toggleNav()"
                  [attr.aria-expanded]="navOpen()"
                  aria-label="Toggle navigation"
                >
                  <span></span>
                  <span></span>
                  <span></span>
                </button>
                <section class="navigation">
                  <ul>
                    <li><a routerLink="/owner/dashboard" class="home" (click)="closeNav()">Home</a></li>
                    <li class="has-sub" [class.open]="openMenu() === 'hotels'">
                      <a href="javascript:void(0)" class="clients submenu-label" (click)="toggleMenu('hotels')">Property Setup</a>
                      <button
                        type="button"
                        class="legacy-sub-toggle"
                        [class.is-open]="openMenu() === 'hotels'"
                        (click)="toggleMenu('hotels')"
                        [attr.aria-expanded]="openMenu() === 'hotels'"
                        aria-label="Toggle Property Setup menu"
                      ></button>
                      <ul class="children legacy-submenu">
                        <li><a routerLink="/owner/property/hotels" (click)="closeNav()">Hotels / Properties</a></li>
                        <li><a routerLink="/owner/amenities-master/categories" (click)="closeNav()">Amenities Master</a></li>
                        <li><a routerLink="/owner/property/rooms" (click)="closeNav()">Room Setup</a></li>
                      </ul>
                    </li>
                    <li class="has-sub"><a routerLink="/owner/hotels" class="clients" (click)="closeNav()">Customer</a></li>
                    <li class="has-sub"><a routerLink="/owner/bookings" class="accounts" (click)="closeNav()">Booking</a></li>
                    <li class="has-sub"><a routerLink="/owner/bookings" class="plans" (click)="closeNav()">Reports</a></li>
                    <li class="has-sub"><a routerLink="/owner/hotels" class="admin" (click)="closeNav()">Admin</a></li>
                    <li class="has-sub"><a routerLink="/owner/hotels" class="plans" (click)="closeNav()">Vendors</a></li>
                    <li><a routerLink="/owner/dashboard" class="help" (click)="closeNav()">Help</a></li>
                  </ul>
                </section>
              </section>
            </section>
            <router-outlet />
          </section>
          <footer class="fullwidth layoutFooter"></footer>
          <section class="clear"></section>
        </section>
      </section>
    </section>
  `,
})
export class OwnerLayoutComponent {
  readonly auth = inject(AuthService);
  readonly openMenu = signal<string | null>(null);
  readonly navOpen = signal(false);

  toggleMenu(menu: string) {
    this.openMenu.update(current => (current === menu ? null : menu));
  }

  toggleNav() {
    this.navOpen.update(open => !open);
  }

  closeNav() {
    this.navOpen.set(false);
  }

  logout() {
    this.auth.logout().subscribe();
  }
}
