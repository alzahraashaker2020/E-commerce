import { LocalDatePipe } from '../../../core/i18n/format.pipe';
import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { MerchantService } from '../../../core/services/merchant.service';
import { ApiService } from '../../../core/services/api.service';
import { StoreCurrencyPipe } from '../../../core/pipes/store-currency.pipe';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';

/**
 * Merchant orders management: lists orders (most recent first) and lets the merchant
 * move an order through its fulfilment statuses.
 */
@Component({
  selector: 'app-merchant-orders',
  standalone: true,
  imports: [RouterLink,LocalDatePipe,TranslatePipe,CommonModule, FormsModule, StoreCurrencyPipe],
  templateUrl: './merchant-orders.component.html',
  styleUrl: './merchant-orders.component.css'
})
export class MerchantOrdersComponent implements OnInit, OnDestroy {
  orders: any[] = [];
  loading = false;
  error: string | null = null;
  statusError: string | null = null;
  page = 1;
  pageSize = 20;
  totalCount = 0;
  filters = { search: '', statusId: null as number | null, paymentStatus: '', fromDate: '', toDate: '' };
  appliedFilters = { ...this.filters };
  filterError = '';
  get hasFilters(): boolean { return Object.values(this.appliedFilters).some(value => !!value); }
  updating = new Set<number>();
  private routeSubscription?: Subscription;
  private ordersSubscription?: Subscription;
  private statusesSubscription?: Subscription;

  get totalPages(): number { return Math.max(1, Math.ceil(this.totalCount / this.pageSize)); }
  get firstResult(): number { return this.totalCount ? (this.page - 1) * this.pageSize + 1 : 0; }
  get lastResult(): number { return Math.min(this.page * this.pageSize, this.totalCount); }

  statuses: any[] = [];

  constructor(private merchant: MerchantService, private api: ApiService, private route: ActivatedRoute, private router: Router, public access: MerchantAccessService) {}

  ngOnInit(): void {
    this.loadStatuses();
    this.routeSubscription = this.route.queryParamMap.subscribe(params => {
      const requestedPage = Number(params.get('page'));
      const requestedSize = Number(params.get('pageSize'));
      this.page = Number.isSafeInteger(requestedPage) && requestedPage > 0 ? requestedPage : 1;
      this.pageSize = [20, 50, 100].includes(requestedSize) ? requestedSize : 20;
      const statusId = Number(params.get('statusId'));
      this.filters = {
        search: (params.get('search') || '').slice(0, 100),
        statusId: Number.isSafeInteger(statusId) && statusId > 0 ? statusId : null,
        paymentStatus: ['Pending', 'Paid', 'CashOnDelivery'].includes(params.get('paymentStatus') || '') ? params.get('paymentStatus')! : '',
        fromDate: this.validDate(params.get('fromDate')),
        toDate: this.validDate(params.get('toDate'))
      };
      this.appliedFilters = { ...this.filters };
      this.filterError = '';
      this.refresh();
    });
  }

  private validDate(value: string | null): string {
    return value && /^\d{4}-\d{2}-\d{2}$/.test(value) && value >= '0001-01-01' && value < '9999-12-31' &&
      !Number.isNaN(Date.parse(value)) && new Date(value).toISOString().slice(0, 10) === value ? value : '';
  }

  applyFilters(): void {
    this.filterError = '';
    if (this.filters.fromDate && this.filters.toDate && this.filters.fromDate > this.filters.toDate) {
      this.filterError = 'The start date must not be after the end date.';
      return;
    }
    this.router.navigate([], { relativeTo: this.route, queryParamsHandling: 'merge', queryParams: {
      page: 1, pageSize: this.pageSize, search: this.filters.search.trim() || null,
      statusId: this.filters.statusId, paymentStatus: this.filters.paymentStatus || null,
      fromDate: this.filters.fromDate || null, toDate: this.filters.toDate || null
    } });
  }

  clearFilters(): void {
    this.filters = { search: '', statusId: null, paymentStatus: '', fromDate: '', toDate: '' };
    this.applyFilters();
  }

  ngOnDestroy(): void {
    this.routeSubscription?.unsubscribe();
    this.ordersSubscription?.unsubscribe();
    this.statusesSubscription?.unsubscribe();
  }

  loadStatuses(): void {
    this.statusError = null;
    this.statusesSubscription = this.api.get<any[]>('merchant/order-statuses').subscribe({
      next: rows => this.statuses = rows,
      error: () => this.statusError = 'Could not load order statuses.'
    });
  }

  goToPage(page: number, pageSize = this.pageSize): void {
    if (this.loading || page < 1) return;
    this.router.navigate([], { relativeTo: this.route, queryParams: { page, pageSize }, queryParamsHandling: 'merge' });
  }

  refresh(clearError = true): void {
    this.ordersSubscription?.unsubscribe();
    if (clearError) this.error = null;
    this.loading = true;
    const active = Object.fromEntries(Object.entries(this.appliedFilters).filter(([, value]) => value !== '' && value !== null));
    this.ordersSubscription = (this.hasFilters ? this.merchant.getOrders(this.page, this.pageSize, active) : this.merchant.getOrders(this.page, this.pageSize)).subscribe({
      next: paged => {
        // The merchant orders endpoint returns a paged result { items, ... }.
        this.orders = paged?.items ?? [];
        this.totalCount = paged?.totalCount ?? 0;
        this.loading = false;
        if (this.page > this.totalPages) this.goToPage(this.totalPages);
      },
      error: () => {
        this.orders = [];
        this.totalCount = 0;
        this.error = 'Could not load orders.';
        this.loading = false;
      }
    });
  }

  changeStatus(order: any, statusId: number): void {
    if (this.updating.has(order.id) || statusId === order.statusId) return;
    this.updating.add(order.id);
    this.error = null;
    this.api.put(`merchant/orders/${order.id}/status`, { statusId }).subscribe({
      next: () => { this.updating.delete(order.id); this.refresh(); },
      error: err => { this.updating.delete(order.id); this.error = err?.error?.message || 'Status update failed.'; this.refresh(false); }
    });
  }

  showTrackingCode(order: any): void {
    this.api.get<{trackingToken:string}>(`merchant/orders/${order.id}/tracking-access`).subscribe({
      next: result => order.trackingToken=result.trackingToken,
      error: () => this.error='Could not retrieve the private tracking code.'
    });
  }
}
