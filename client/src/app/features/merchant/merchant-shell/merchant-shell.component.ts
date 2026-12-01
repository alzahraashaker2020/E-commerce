import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { Component, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';
import { CommonModule } from '@angular/common';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MerchantAuthService } from '../../../core/services/merchant-auth.service';
import { ApiService } from '../../../core/services/api.service';
import { RuntimeService } from '../../../core/services/runtime.service';

interface MerchantNavigationLink {
  label: string;
  path: string;
  feature?: string;
  saas?: boolean;
  operations?: boolean;
  queryParams?:Record<string,string>;
}

/**
 * Merchant shell: a sidebar of management links plus the routed merchant outlet.
 * Rendered only for authenticated merchants (guarded by merchantGuard).
 */
@Component({
  selector: 'app-merchant-shell',
  standalone: true,
  imports: [TranslatePipe,CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './merchant-shell.component.html',
  styleUrl: './merchant-shell.component.css'
})
export class MerchantShellComponent {
  readonly access = inject(MerchantAccessService);
  username: string | null;
  sellingPaused = false;
  merchantMenuOpen=false;
  readonly openGroups=new Set<string>();
  toggleGroup(title:string):void{
    if(this.openGroups.has(title))this.openGroups.delete(title);else this.openGroups.add(title);
  }
  private revealCurrentGroup():void{
    const path=this.router.url.split(/[?#]/)[0];
    const group=this.navigation.find(g=>g.links.some(link=>this.visible(link)&&
      (path==='/merchant/'+link.path||path.startsWith('/merchant/'+link.path+'/'))));
    if(group)this.openGroups.add(group.title);
  }
  readonly navigation: { title: string; links: MerchantNavigationLink[] }[] = [
    { title: 'Overview', links: [{ label: 'Sales overview', path: 'dashboard' },{label:'Product profitability',path:'profitability'}] },
    { title: 'Sales & orders', links: [
      { label: 'Orders', path: 'orders' }, { label: 'Returns and refunds', path: 'returns' },
      { label: 'COD collection follow-up', path: 'collections' }, { label: 'Customers', path: 'customers' },
      { label: 'Delivery and shipping', path: 'delivery' }
    ] },
    { title: 'Products & inventory', links: [
      { label: 'Products', path: 'products' }, { label: 'Categories', path: 'categories' },
      { label: 'Sizes', path: 'sizes' }, { label: 'Colors', path: 'colors' },
      { label: 'Inventory alerts', path: 'inventory' },
      { label: 'Inventory movements', path: 'inventory-movements' },
      { label: 'Product costs', path: 'costs' }
    ] },
    { title: 'Marketing', links: [{label:'Marketing center',path:'marketing',feature:'Newsletter'},{ label: 'Discounts', path: 'discounts', feature: 'Discounts' }] },
    { title: 'Store settings', links: [
      { label: 'Store identity & settings', path: 'storefront',queryParams:{tab:'settings'}, feature: 'StorefrontDesign' },
      { label: 'Content & pages', path: 'storefront',queryParams:{tab:'content'}, feature: 'StorefrontDesign' },
      { label: 'Themes & colors', path: 'storefront',queryParams:{tab:'themes'}, feature: 'StorefrontDesign' },
      { label: 'Languages & translations', path: 'languages', feature: 'StorefrontDesign' },
      { label: 'Currencies', path: 'currencies' }, { label: 'Order statuses', path: 'order-statuses' },
      { label: 'Email notifications', path: 'notifications' }
    ] },
    { title: 'Account & operations', links: [
      { label: 'Store activity', path: 'activity' },
      { label: 'Employees & permissions', path: 'staff' },
      { label: 'My access', path: 'my-access' },
      { label: 'My subscription', path: 'subscription', saas: true },
      { label: 'Backups and operations', path: 'operations', operations: true }
    ] }
  ];

  visible(link: { path?: string; feature?: string; saas?: boolean; operations?: boolean }): boolean {
    return !!link.path && this.access.routeAllowed(link.path) && (!link.feature || this.runtime.hasFeature(link.feature)) &&
      (!link.saas || this.runtime.saasEnabled) && (!link.operations || this.runtime.operationsEnabled);
  }

  groupVisible(group: { links: MerchantNavigationLink[] }): boolean {
    return group.links.some(link => this.visible(link));
  }

  constructor(private auth: MerchantAuthService, private router: Router, api: ApiService, public runtime:RuntimeService) {
    const order=['Overview','Store settings','Products & inventory','Sales & orders','Marketing','Account & operations'];
    this.navigation.sort((a,b)=>order.indexOf(a.title)-order.indexOf(b.title));
    this.revealCurrentGroup();
    this.router.events.pipe(takeUntilDestroyed()).subscribe(event=>{
      if(event instanceof NavigationEnd)this.revealCurrentGroup();
    });
    // Assigned in the constructor body so `auth` is initialised first (TS2729).
    this.username = this.auth.getUsername();
    if(runtime.saasEnabled && this.access.owner)api.get<{canSell: boolean}>('merchant/subscription').subscribe({next: value => this.sellingPaused = !value.canSell, error: () => {}});
  }

  /** Signs out and returns to the merchant login. */
  logout(): void {
    this.auth.logout();
    this.router.navigate(['/merchant/login']);
  }
}
