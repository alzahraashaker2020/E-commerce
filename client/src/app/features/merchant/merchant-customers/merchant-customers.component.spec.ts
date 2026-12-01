import { BehaviorSubject, of, Subject, throwError } from 'rxjs';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { MerchantCustomersComponent } from './merchant-customers.component';
import { MerchantService } from '../../../core/services/merchant.service';

describe('Merchant customers browsing', () => {
  let component: MerchantCustomersComponent;
  let merchant: jasmine.SpyObj<MerchantService>;
  let router: jasmine.SpyObj<Router>;
  let params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  beforeEach(() => {
    merchant = jasmine.createSpyObj('MerchantService', ['getCustomers']); router = jasmine.createSpyObj('Router', ['navigate']);
    params = new BehaviorSubject(convertToParamMap({ page: '2', search: 'Buyer', marketingConsent: 'false' }));
    merchant.getCustomers.and.returnValue(of({ items: [{ id: 21, fullName: 'Buyer', email: 'buyer@example.invalid', phone: null, marketingConsent: false }], totalCount: 41, page: 2, pageSize: 20 }));
    component = new MerchantCustomersComponent(merchant, { queryParamMap: params } as unknown as ActivatedRoute, router);
  });
  afterEach(() => component.ngOnDestroy());
  it('reads the paged envelope and preserves false consent as a real server filter', () => {
    component.ngOnInit(); expect(component.customers[0].id).toBe(21); expect(component.totalCount).toBe(41);
    expect(merchant.getCustomers).toHaveBeenCalledWith(2, 20, { search: 'Buyer', marketingConsent: false });
    component.goToPage(3); expect(router.navigate).toHaveBeenCalledWith([], jasmine.objectContaining({ queryParams: { page: 3, pageSize: 20 }, queryParamsHandling: 'merge' }));
    component.clearFilters(); expect(router.navigate).toHaveBeenCalledWith([], jasmine.objectContaining({ queryParams: { page: 1, pageSize: 20, search: null, marketingConsent: null } }));
  });
  it('keeps errors separate from empty results and discards stale page responses', () => {
    const pending = new Subject<any>(); merchant.getCustomers.and.returnValue(pending); component.ngOnInit();
    merchant.getCustomers.and.returnValue(throwError(() => new Error('offline'))); params.next(convertToParamMap({ page: '3' }));
    pending.next({ items: [{ id: 999 }], totalCount: 1 });
    expect(component.customers).toEqual([]); expect(component.error).toBe('Could not load customers.'); expect(component.loading).toBeFalse();
  });
});
