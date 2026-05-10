import { Routes } from '@angular/router';
import { BillingPromotionsShellComponent } from './billing-promotions-shell.component';

export const BILLING_PROMOTIONS_ROUTES: Routes = [
  {
    path: '',
    component: BillingPromotionsShellComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'payment-methods' },
      {
        path: 'payment-methods',
        loadComponent: () => import('./payment-method-page.component').then(m => m.PaymentMethodPageComponent),
      },
      {
        path: 'promo-codes-discounts',
        loadComponent: () => import('./promo-code-page.component').then(m => m.PromoCodePageComponent),
      },
    ],
  },
];
