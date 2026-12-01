import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiService } from './api.service';

export interface MerchantAccessView { isOwner: boolean; username: string; roleName: string; permissions: string[]; }
@Injectable({ providedIn: 'root' })
export class MerchantAccessService {
  session: MerchantAccessView | null = null;
  constructor(private api: ApiService) {}
  async load(): Promise<void> { this.session = null; this.session = await firstValueFrom(this.api.get<MerchantAccessView>('merchant/session')); }
  can(permission: string): boolean { return !!this.session && (this.session.isOwner || this.session.permissions.includes(permission)); }
  get owner(): boolean { return this.session?.isOwner === true; }
  routeAllowed(path: string): boolean {
    if (!this.session) return false;
    if (this.owner || path === 'my-access') return true;
    const permissions: Record<string, string> = {
      'products/import':'catalog.manage','customers/:id':'customers.view',
      marketing:'marketing.manage',costs:'costs.view',profitability:'profitability.view',
      dashboard: 'reports.view', products: 'catalog.view', categories: 'catalog.manage', sizes: 'catalog.manage', colors: 'catalog.manage', inventory: 'catalog.view', 'inventory-movements': 'catalog.view',
      orders: 'orders.view', 'orders/:id': 'orders.view', customers: 'customers.view', returns: 'returns.view', collections: 'finance.view',
      delivery: 'settings.manage', currencies: 'settings.manage', 'order-statuses': 'settings.manage', discounts: 'discounts.manage',
      storefront: 'design.manage', languages: 'design.manage', notifications: 'notifications.manage', activity: 'activity.view'
    };
    return !!permissions[path] && this.can(permissions[path]);
  }
  get landing(): string {
    return '/merchant/' + (['dashboard', 'marketing', 'profitability', 'costs', 'orders', 'products', 'customers', 'collections', 'inventory', 'storefront', 'discounts', 'my-access'].find(path => this.routeAllowed(path)) || 'my-access');
  }
}
