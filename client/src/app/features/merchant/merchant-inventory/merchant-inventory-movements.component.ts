import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { ApiService } from '../../../core/services/api.service';
import { PagedResult } from '../../../core/models/api.models';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';
import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { LocalDatePipe } from '../../../core/i18n/format.pipe';

export interface InventoryMovementRow {
  id: string; productId: number; variantId: number | null; productName: string; variantLabel: string; sku: string;
  quantityBefore: number; change: number; quantityAfter: number; kind: string; reason: string;
  actorId: string; actorName: string; actorRole: string; orderId: number | null; orderNumber: string; reference: string; createdAtUtc: string;
}
@Component({ standalone: true, imports: [CommonModule, FormsModule, RouterLink, TranslatePipe, LocalDatePipe],
  templateUrl: './merchant-inventory-movements.component.html', styleUrl: './merchant-inventory-movements.component.css' })
export class MerchantInventoryMovementsComponent implements OnInit, OnDestroy {
  readonly kinds: Record<string, string> = { Opening: 'Opening stock', CatalogAdjustment: 'Catalog stock adjustment', CatalogRemoval: 'Catalog stock removed', OrderDeducted: 'Order stock deduction', OrderCancelled: 'Order cancellation', ReturnRestocked: 'Return restocked' };
  readonly kindKeys = Object.keys(this.kinds);
  rows: InventoryMovementRow[] = []; loading = false; error = ''; filterError = '';
  page = 1; pageSize = 20; totalCount = 0; productId: number | null = null; variantId: number | null = null;
  filters = { search: '', kind: '', fromDate: '', toDate: '' };
  private appliedFilters = { ...this.filters };
  private request?: Subscription; private routeRequest?: Subscription;
  constructor(private api: ApiService, private route: ActivatedRoute, private router: Router, public access: MerchantAccessService) {}
  get totalPages(): number { return Math.max(1, Math.ceil(this.totalCount / this.pageSize)); }
  get firstResult(): number { return this.totalCount ? (this.page - 1) * this.pageSize + 1 : 0; }
  get lastResult(): number { return Math.min(this.page * this.pageSize, this.totalCount); }
  get hasFilters(): boolean { return !!this.productId || !!this.variantId || Object.values(this.appliedFilters).some(v => !!v); }
  private positive(value: string | null): number | null { const n = Number(value); return Number.isSafeInteger(n) && n > 0 ? n : null; }
  private date(value: string | null): string { return value && /^\d{4}-\d{2}-\d{2}$/.test(value) && value >= '0001-01-01' && value < '9999-12-31' && !Number.isNaN(Date.parse(value)) && new Date(value).toISOString().slice(0,10) === value ? value : ''; }
  ngOnInit(): void {
    this.routeRequest = this.route.queryParamMap.subscribe(params => {
      this.page = this.positive(params.get('page')) || 1; const size = Number(params.get('pageSize'));
      this.pageSize = [20,50,100].includes(size) ? size : 20;
      this.productId = this.positive(params.get('productId')); this.variantId = this.positive(params.get('variantId'));
      this.filters = { search: (params.get('search') || '').slice(0,100), kind: this.kindKeys.includes(params.get('kind') || '') ? params.get('kind')! : '', fromDate: this.date(params.get('fromDate')), toDate: this.date(params.get('toDate')) };
      this.appliedFilters = { ...this.filters }; this.filterError = ''; this.load();
    });
  }
  ngOnDestroy(): void { this.request?.unsubscribe(); this.routeRequest?.unsubscribe(); }
  applyFilters(): void {
    this.filterError = '';
    if (this.filters.fromDate && this.filters.toDate && this.filters.fromDate > this.filters.toDate) { this.filterError = 'The start date must not be after the end date.'; return; }
    this.router.navigate([], { relativeTo: this.route, queryParamsHandling: 'merge', queryParams: { page: 1, pageSize: this.pageSize,
      productId: this.productId, variantId: this.variantId, search: this.filters.search.trim() || null, kind: this.filters.kind || null, fromDate: this.filters.fromDate || null, toDate: this.filters.toDate || null } });
  }
  clearFilters(): void { this.filters = { search: '', kind: '', fromDate: '', toDate: '' }; this.productId = null; this.variantId = null; this.applyFilters(); }
  goToPage(page: number, pageSize = this.pageSize): void { if (!this.loading && page > 0) this.router.navigate([], { relativeTo: this.route, queryParamsHandling: 'merge', queryParams: { page, pageSize } }); }
  load(): void {
    this.request?.unsubscribe(); this.loading = true; this.error = '';
    this.request = this.api.get<PagedResult<InventoryMovementRow>>('merchant/inventory/movements', { page: this.page, pageSize: this.pageSize,
      productId: this.productId, variantId: this.variantId, search: this.appliedFilters.search || undefined, kind: this.appliedFilters.kind || undefined, fromDate: this.appliedFilters.fromDate || undefined, toDate: this.appliedFilters.toDate || undefined }).subscribe({
      next: result => { this.rows = result.items; this.totalCount = result.totalCount; this.loading = false; if (this.page > this.totalPages) this.goToPage(this.totalPages); },
      error: e => { this.rows = []; this.totalCount = 0; this.loading = false; this.error = e?.error?.message || 'Could not load inventory movements.'; }
    });
  }
}
