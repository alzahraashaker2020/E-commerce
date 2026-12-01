import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { MerchantService, MerchantCustomerRow } from '../../../core/services/merchant.service';

@Component({ selector: 'app-merchant-customers', standalone: true,
  imports: [RouterLink,TranslatePipe, CommonModule, FormsModule],
  templateUrl: './merchant-customers.component.html', styleUrl: './merchant-customers.component.css' })
export class MerchantCustomersComponent implements OnInit, OnDestroy {
  customers: MerchantCustomerRow[] = [];
  loading = false;
  error: string | null = null;
  search = '';
  consent = '';
  appliedSearch = '';
  appliedConsent = '';
  page = 1;
  pageSize = 20;
  totalCount = 0;
  private routeRequest?: Subscription;
  private request?: Subscription;
  get totalPages(): number { return Math.max(1, Math.ceil(this.totalCount / this.pageSize)); }
  get firstResult(): number { return this.totalCount ? (this.page - 1) * this.pageSize + 1 : 0; }
  get lastResult(): number { return Math.min(this.page * this.pageSize, this.totalCount); }
  get hasFilters(): boolean { return !!this.appliedSearch || !!this.appliedConsent; }
  constructor(private merchant: MerchantService, private route: ActivatedRoute, private router: Router) {}
  ngOnInit(): void {
    this.routeRequest = this.route.queryParamMap.subscribe(params => {
      const page = Number(params.get('page')), size = Number(params.get('pageSize'));
      this.page = Number.isSafeInteger(page) && page > 0 ? page : 1;
      this.pageSize = [20, 50, 100].includes(size) ? size : 20;
      this.search = this.appliedSearch = (params.get('search') || '').slice(0, 100);
      this.consent = this.appliedConsent = ['true', 'false'].includes(params.get('marketingConsent') || '') ? params.get('marketingConsent')! : '';
      this.refresh();
    });
  }
  ngOnDestroy(): void { this.routeRequest?.unsubscribe(); this.request?.unsubscribe(); }
  applyFilters(): void {
    this.router.navigate([], { relativeTo: this.route, queryParamsHandling: 'merge', queryParams: {
      page: 1, pageSize: this.pageSize, search: this.search.trim() || null, marketingConsent: this.consent || null
    } });
  }
  clearFilters(): void { this.search = ''; this.consent = ''; this.applyFilters(); }
  goToPage(page: number, pageSize = this.pageSize): void {
    if (this.loading || page < 1) return;
    this.router.navigate([], { relativeTo: this.route, queryParamsHandling: 'merge', queryParams: { page, pageSize } });
  }
  refresh(): void {
    this.request?.unsubscribe(); this.loading = true; this.error = null;
    this.request = this.merchant.getCustomers(this.page, this.pageSize, {
      search: this.appliedSearch || undefined,
      marketingConsent: this.appliedConsent ? this.appliedConsent === 'true' : undefined
    }).subscribe({
      next: result => { this.customers = result.items; this.totalCount = result.totalCount; this.loading = false;
        if (this.page > this.totalPages) this.goToPage(this.totalPages); },
      error: () => { this.customers = []; this.totalCount = 0; this.loading = false; this.error = 'Could not load customers.'; }
    });
  }
}
