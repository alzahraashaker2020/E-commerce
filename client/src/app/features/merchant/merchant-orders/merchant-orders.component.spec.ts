import { BehaviorSubject, of, Subject, throwError } from 'rxjs';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { MerchantOrdersComponent } from './merchant-orders.component';
import { MerchantService } from '../../../core/services/merchant.service';
import { ApiService } from '../../../core/services/api.service';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';

describe('Merchant order paging', () => {
  let component: MerchantOrdersComponent;
  let merchant: jasmine.SpyObj<MerchantService>;
  let api: jasmine.SpyObj<ApiService>;
  let router: jasmine.SpyObj<Router>;
  let params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;

  beforeEach(() => {
    params = new BehaviorSubject(convertToParamMap({ page: '3', pageSize: '20' }));
    merchant = jasmine.createSpyObj('MerchantService', ['getOrders']);
    merchant.getOrders.and.returnValue(of({ items: [{ id: 41 }], totalCount: 65 }));
    api = jasmine.createSpyObj('ApiService', ['get', 'put']);
    api.get.and.returnValue(of([]));
    router = jasmine.createSpyObj('Router', ['navigate']);
    component = new MerchantOrdersComponent(merchant, api, { queryParamMap: params } as unknown as ActivatedRoute, router, { can: () => true } as unknown as MerchantAccessService);
  });

  afterEach(() => component.ngOnDestroy());

  it('restores filters from URL and sends them to the server for the full result set', () => {
    params.next(convertToParamMap({ page: '2', search: 'Buyer', statusId: '3', paymentStatus: 'Paid', fromDate: '2026-11-01', toDate: '2026-11-17' }));
    component.ngOnInit();
    expect(merchant.getOrders).toHaveBeenCalledWith(2, 20, { search: 'Buyer', statusId: 3, paymentStatus: 'Paid', fromDate: '2026-11-01', toDate: '2026-11-17' });
    component.clearFilters();
    expect(router.navigate).toHaveBeenCalledWith([], jasmine.objectContaining({ queryParams: jasmine.objectContaining({ page: 1, search: null, statusId: null, paymentStatus: null, fromDate: null, toDate: null }) }));
  });

  it('rejects reversed dates without a request or navigation', () => {
    component.filters.fromDate = '2026-11-17'; component.filters.toDate = '2026-11-01';
    component.applyFilters();
    expect(component.filterError).toBeTruthy();
    expect(router.navigate).not.toHaveBeenCalled();
    expect(merchant.getOrders).not.toHaveBeenCalled();
  });

  it('restores the page from the URL and requests that server page', () => {
    component.ngOnInit();
    expect(merchant.getOrders).toHaveBeenCalledWith(3, 20);
    expect(component.firstResult).toBe(41);
    expect(component.lastResult).toBe(60);
    expect(component.totalPages).toBe(4);
    component.goToPage(4);
    expect(router.navigate).toHaveBeenCalledWith([], jasmine.objectContaining({ queryParams: { page: 4, pageSize: 20 } }));
  });

  it('normalizes invalid paging and responds to browser back navigation', () => {
    component.ngOnInit();
    params.next(convertToParamMap({ page: '-2', pageSize: '900' }));
    expect(merchant.getOrders).toHaveBeenCalledWith(1, 20);
    params.next(convertToParamMap({ page: '2', pageSize: '50' }));
    expect(merchant.getOrders).toHaveBeenCalledWith(2, 50);
  });

  it('cancels stale page reads so older responses cannot replace a new page', () => {
    const first = new Subject<any>();
    merchant.getOrders.and.returnValue(first);
    component.ngOnInit();
    merchant.getOrders.and.returnValue(of({ items: [{ id: 99 }], totalCount: 100 }));
    params.next(convertToParamMap({ page: '4', pageSize: '20' }));
    first.next({ items: [{ id: 1 }], totalCount: 1 });
    expect(component.orders[0].id).toBe(99);
  });

  it('keeps status failures visible and prevents duplicate pending updates', () => {
    component.ngOnInit();
    const pending = new Subject<any>();
    api.put.and.returnValue(pending);
    component.changeStatus({ id: 41, statusId: 1 }, 2);
    component.changeStatus({ id: 41, statusId: 1 }, 2);
    expect(api.put).toHaveBeenCalledTimes(1);
    pending.error({ error: { message: 'Transition rejected' } });
    expect(component.error).toBe('Transition rejected');
    expect(component.updating.has(41)).toBeFalse();
  });

  it('does not turn a failed list request into a successful empty result', () => {
    merchant.getOrders.and.returnValue(throwError(() => new Error('offline')));
    component.ngOnInit();
    expect(component.error).toBe('Could not load orders.');
    expect(component.loading).toBeFalse();
  });

  it('returns to the last available page after totals shrink', () => {
    merchant.getOrders.and.returnValue(of({ items: [], totalCount: 2 }));
    component.ngOnInit();
    expect(router.navigate).toHaveBeenCalledWith([], jasmine.objectContaining({ queryParams: { page: 1, pageSize: 20 } }));
  });
});
