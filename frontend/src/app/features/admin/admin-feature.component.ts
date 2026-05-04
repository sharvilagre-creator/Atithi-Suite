import { Component, inject, signal, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { findAdminFeature, type AdminFeature } from './admin-feature.config';

@Component({
  selector: 'app-admin-feature',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="space-y-6">
      <header class="flex flex-col gap-3 lg:flex-row lg:items-start lg:justify-between">
        <div>
          <p class="text-sm font-semibold text-primary">{{ feature().spec }}</p>
          <h1 class="mt-1 text-2xl font-bold text-gray-900">{{ feature().title }}</h1>
          <p class="mt-2 max-w-3xl text-sm text-gray-600">{{ feature().purpose }}</p>
        </div>
        <span class="inline-flex w-fit items-center rounded-lg bg-white px-3 py-2 text-sm font-semibold text-gray-700 shadow-sm">
          {{ feature().priority }}
        </span>
      </header>

      <section class="grid gap-4 xl:grid-cols-3">
        <div class="rounded-lg bg-white p-5 shadow-sm">
          <h2 class="text-sm font-semibold uppercase text-gray-500">Admin Records</h2>
          <div class="mt-4 flex flex-wrap gap-2">
            @for (record of feature().records; track record) {
              <span class="rounded-lg border border-gray-200 px-3 py-2 text-sm text-gray-700">{{ record }}</span>
            }
          </div>
        </div>

        <div class="rounded-lg bg-white p-5 shadow-sm xl:col-span-2">
          <h2 class="text-sm font-semibold uppercase text-gray-500">Admin Actions</h2>
          <div class="mt-4 grid gap-3 md:grid-cols-2">
            @for (action of feature().adminActions; track action) {
              <button
                type="button"
                class="flex items-center justify-between rounded-lg border border-gray-200 bg-gray-50 px-4 py-3 text-left text-sm font-medium text-gray-800 hover:border-primary hover:bg-white"
              >
                <span>{{ action }}</span>
                <span aria-hidden="true">&rsaquo;</span>
              </button>
            }
          </div>
        </div>
      </section>

      <section class="rounded-lg bg-white p-5 shadow-sm">
        <div class="flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between">
          <div>
            <h2 class="text-base font-semibold text-gray-900">Backend Ownership</h2>
            <p class="mt-1 text-sm text-gray-600">
              Core booking, pricing, cancellation, payment, inventory, and availability decisions stay in ASP.NET Core APIs.
            </p>
          </div>
          <a routerLink="/admin/reporting-audit" class="rounded-lg bg-primary px-4 py-2 text-sm font-semibold text-white hover:bg-primary-dark">
            Audit Trail
          </a>
        </div>
      </section>
    </div>
  `,
})
export class AdminFeatureComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  readonly feature = signal<AdminFeature>(findAdminFeature(null));

  ngOnInit() {
    this.route.data.subscribe(data => {
      this.feature.set(findAdminFeature(data['featurePath']));
    });
  }
}
