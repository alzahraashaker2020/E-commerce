import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { ApiService } from '../../../core/services/api.service';
import { RuntimeService } from '../../../core/services/runtime.service';

type SetupChecks = Record<'categories' | 'products' | 'stock' | 'currency' | 'shipping', boolean>;

@Component({ selector: 'app-merchant-setup', standalone: true, imports: [CommonModule, RouterLink, TranslatePipe],
  template: `<section class="card setup" [attr.aria-label]="'Store setup checklist' | t">
    <header><div><h2>{{ 'Store setup checklist' | t }}</h2><p>{{ 'Basic checks from your current store data. Review policies and payment before launch.' | t }}</p></div><button type="button" class="btn btn-outline btn-sm" (click)="load()" [disabled]="loading">{{ 'Refresh' | t }}</button></header>
    <p *ngIf="loading" role="status">{{ 'Loading…' | t }}</p>
    <p *ngIf="error" class="alert alert-error" role="alert">{{ 'Could not check store setup. Please try again.' | t }}</p>
    <ng-container *ngIf="checks && !loading && !error">
      <p class="summary" aria-live="polite"><bdi dir="ltr">{{ completed }} / {{ steps.length }}</bdi> {{ 'basic checks completed' | t }}</p>
      <ul><li *ngFor="let step of steps" [class.complete]="checks[step.key]">
        <span class="check" aria-hidden="true">{{ checks[step.key] ? '✓' : '○' }}</span>
        <div><strong>{{ step.title | t }}</strong><small>{{ step.reason | t }}</small><span class="state">{{ (checks[step.key] ? 'Completed' : 'Needs attention') | t }}</span></div>
        <a [routerLink]="step.path">{{ 'Review' | t }}<span class="sr-only"> {{ step.title | t }}</span></a>
      </li></ul>
    </ng-container>
  </section>`,
  styles: [`:host{display:block;margin-bottom:24px}.setup header{display:flex;justify-content:space-between;gap:16px;align-items:start}.setup h2{margin:0;font-size:20px}.setup p{font-size:13px;color:var(--muted)}.setup ul{padding:0;margin:0;list-style:none;display:grid;grid-template-columns:repeat(auto-fit,minmax(250px,1fr));gap:12px}.setup li{border:1px solid var(--border);border-radius:12px;padding:14px;display:flex;align-items:start;gap:10px;min-width:0}.setup li>div{flex:1;min-width:0}.setup strong,.setup small,.state{display:block}.setup strong{font-size:14px}.setup small{font-size:12px;line-height:1.7;color:var(--muted);margin:5px 0}.state{font-size:11px;color:#8b5b16}.complete .state,.check{color:#205c50}.check{font-size:20px}.setup a{font-size:12px;white-space:nowrap}.setup .summary{font-weight:700;color:var(--ink)}.sr-only{position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%)}@media(max-width:400px){.setup ul{grid-template-columns:minmax(0,1fr)}}`]
})
export class MerchantSetupComponent implements OnInit, OnDestroy {
  checks: SetupChecks | null = null;
  loading = false;
  error = false;
  private request?: Subscription;
  constructor(private api: ApiService, private runtime: RuntimeService) {}
  get steps(): { key: keyof SetupChecks; title: string; reason: string; path: string }[] {
    const steps: { key: keyof SetupChecks; title: string; reason: string; path: string }[] = [
      { key: 'categories', title: 'Create a category', reason: 'At least one category exists.', path: '/merchant/categories' },
      { key: 'products', title: 'Add an active product', reason: 'At least one product is active.', path: '/merchant/products' }
    ];
    if (this.runtime.commerceEnabled) steps.push(
      { key: 'stock', title: 'Prepare available stock', reason: 'An active product or active variant has stock.', path: '/merchant/products' },
      { key: 'currency', title: 'Check your store currency', reason: 'The store currency is configured and active.', path: '/merchant/currencies' },
      { key: 'shipping', title: 'Configure delivery', reason: 'An active delivery area and governorate use the store currency.', path: '/merchant/delivery' }
    );
    return steps;
  }
  get completed(): number { return this.steps.filter(s => this.checks?.[s.key] === true).length; }
  ngOnInit(): void { this.load(); }
  ngOnDestroy(): void { this.request?.unsubscribe(); }
  load(): void {
    this.request?.unsubscribe(); this.loading = true; this.error = false; this.checks = null;
    this.request = this.api.get<SetupChecks>('merchant/setup').subscribe({ next: data => { this.checks = data; this.loading = false; }, error: () => { this.error = true; this.loading = false; } });
  }
}
