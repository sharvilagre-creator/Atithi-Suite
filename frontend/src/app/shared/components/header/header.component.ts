import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { LanguageSelectorComponent } from '../language-selector/language-selector.component';

interface NavItem {
  label: string;
  routerLink: string;
  fragment?: string;
  exact?: boolean;
}

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, LanguageSelectorComponent],
  template: `
    <header class="fixed inset-x-0 top-0 z-50 border-b border-white/10 bg-[#090706]/55 text-white shadow-[0_10px_40px_rgba(0,0,0,.22)] backdrop-blur-md">
      <div class="mx-auto grid h-20 max-w-[1500px] grid-cols-[48px_1fr_auto] items-center gap-3 px-5 sm:px-8 xl:hidden">
        <button type="button" (click)="menuOpen.set(!menuOpen())" class="grid h-11 w-11 place-items-center border border-white/25 text-white" aria-label="Toggle menu">
          <span class="grid gap-1.5">
            <span class="block h-0.5 w-6 bg-current"></span>
            <span class="block h-0.5 w-6 bg-current"></span>
            <span class="block h-0.5 w-6 bg-current"></span>
          </span>
        </button>

        <a routerLink="/" class="justify-self-center text-center" aria-label="Sai Dwarka Ashirwad home">
          <span class="block text-2xl font-black uppercase leading-none sm:text-3xl">Sai Dwarka Ashirwad shirdi</span>
          <span class="mt-1 block text-[10px] font-bold uppercase text-white/70">Juhu Beach Mumbai</span>
        </a>

        <a routerLink="/booking-search" class="justify-self-end bg-[#ff8a2a] px-4 py-3 text-xs font-black uppercase text-black shadow-[0_14px_34px_rgba(255,138,42,.2)] transition hover:-translate-y-0.5 hover:bg-[#ffa051] sm:px-5">
          Book Online
        </a>
      </div>

      <div class="mx-auto hidden h-[76px] max-w-[1900px] items-center justify-center gap-4 px-6 xl:flex 2xl:gap-7 2xl:px-10">
        <nav class="flex min-w-0 items-center justify-end gap-3 text-[9px] font-black uppercase 2xl:gap-5 2xl:text-xs">
          @for (item of leftNav; track item.label) {
            <a
              [routerLink]="item.routerLink"
              [fragment]="item.fragment"
              routerLinkActive="text-[#ff8a2a]"
              [routerLinkActiveOptions]="{ exact: item.exact ?? false }"
              class="whitespace-nowrap text-white/80 transition hover:text-[#ff8a2a]"
            >
              {{ item.label }}
            </a>
          }
        </nav>

        <a routerLink="/" class="shrink-0 text-center" aria-label="Sai Dwarka Ashirwad home">
          <span class="block whitespace-nowrap text-[26px] font-black uppercase leading-none 2xl:text-[32px]">Sai Dwarka Ashirwad</span>
          <span class="mt-1 block text-[10px] font-bold uppercase text-white/70">Juhu Beach Mumbai</span>
        </a>

        <nav class="flex min-w-0 items-center gap-3 text-[9px] font-black uppercase 2xl:gap-5 2xl:text-xs">
          @for (item of rightNav; track item.label) {
            <a
              [routerLink]="item.routerLink"
              [fragment]="item.fragment"
              routerLinkActive="text-[#ff8a2a]"
              class="whitespace-nowrap text-white/80 transition hover:text-[#ff8a2a]"
            >
              {{ item.label }}
            </a>
          }
        </nav>

        <a routerLink="/booking-search" class="shrink-0 bg-[#ff8a2a] px-5 py-3 text-xs font-black uppercase text-black shadow-[0_14px_34px_rgba(255,138,42,.2)] transition hover:-translate-y-0.5 hover:bg-[#ffa051] 2xl:px-6">
          Book Online
        </a>

        <div class="flex shrink-0 items-center gap-2 text-[10px] font-black uppercase 2xl:text-xs">
          @if (auth.isAuthenticated()) {
            <a
              [routerLink]="auth.isCustomer() ? '/bookings/my' : auth.defaultAuthenticatedUrl()"
              class="whitespace-nowrap border border-white/25 px-3 py-2 text-white/85 transition hover:border-[#ff8a2a] hover:text-[#ff8a2a]"
            >
              {{ auth.isCustomer() ? 'My Bookings' : 'Dashboard' }}
            </a>
            <button
              type="button"
              (click)="logout()"
              class="whitespace-nowrap border border-white/25 px-3 py-2 text-white/85 transition hover:border-[#ff8a2a] hover:text-[#ff8a2a]"
            >
              Logout
            </button>
          } @else {
            <a routerLink="/auth/login" class="whitespace-nowrap border border-white/25 px-3 py-2 text-white/85 transition hover:border-[#ff8a2a] hover:text-[#ff8a2a]">
              Login
            </a>
            <a routerLink="/auth/register" class="whitespace-nowrap bg-white px-3 py-2 text-black transition hover:bg-[#ff8a2a]">
              Sign Up
            </a>
          }
        </div>
        <app-language-selector class="text-white" />
      </div>

      @if (menuOpen()) {
        <nav class="border-t border-white/10 bg-[#100d0b] px-5 py-5 xl:hidden">
          <div class="grid gap-2 text-sm font-black uppercase">
            @for (item of mobileNav; track item.label) {
              <a [routerLink]="item.routerLink" [fragment]="item.fragment" (click)="menuOpen.set(false)" class="px-2 py-3 text-white/80 hover:bg-white/5 hover:text-[#ff8a2a]">
                {{ item.label }}
              </a>
            }
            @if (auth.isAuthenticated()) {
              <a
                [routerLink]="auth.isCustomer() ? '/bookings/my' : auth.defaultAuthenticatedUrl()"
                (click)="menuOpen.set(false)"
                class="px-2 py-3 text-white/80 hover:bg-white/5 hover:text-[#ff8a2a]"
              >
                {{ auth.isCustomer() ? 'My Bookings' : 'Dashboard' }}
              </a>
              <button type="button" (click)="logout(); menuOpen.set(false)" class="px-2 py-3 text-left text-white/80 hover:bg-white/5 hover:text-[#ff8a2a]">
                Logout
              </button>
            } @else {
              <a routerLink="/auth/login" (click)="menuOpen.set(false)" class="px-2 py-3 text-white/80 hover:bg-white/5 hover:text-[#ff8a2a]">
                Login
              </a>
              <a routerLink="/auth/register" (click)="menuOpen.set(false)" class="px-2 py-3 text-white/80 hover:bg-white/5 hover:text-[#ff8a2a]">
                Sign Up
              </a>
            }
          </div>
        </nav>
      }
    </header>
  `,
})
export class HeaderComponent {
  readonly auth = inject(AuthService);
  readonly menuOpen = signal(false);

  readonly leftNav: NavItem[] = [
    { label: 'Home', routerLink: '/', exact: true },
    { label: 'Accommodation', routerLink: '/accommodation', exact: false },
    { label: 'Food & Beverage', routerLink: '/', fragment: 'dining', exact: false },
    { label: 'Banquets', routerLink: '/', fragment: 'banquets', exact: false },
  ];

  readonly rightNav: NavItem[] = [
    { label: 'Ocean View Gym', routerLink: '/', fragment: 'gym', exact: false },
    { label: 'Plan a Wedding', routerLink: '/', fragment: 'weddings' },
    { label: 'Promotions', routerLink: '/', fragment: 'promotions' },
    { label: 'Gallery', routerLink: '/gallery' },
    { label: 'CSR', routerLink: '/', fragment: 'csr' },
    { label: 'Blog', routerLink: '/', fragment: 'blog' },
  ];

  readonly mobileNav: NavItem[] = [...this.leftNav, ...this.rightNav, { label: 'Contact', routerLink: '/contact' }];

  logout() {
    this.auth.logout().subscribe();
  }
}
