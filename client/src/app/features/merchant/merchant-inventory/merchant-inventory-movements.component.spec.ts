import { BehaviorSubject, of, Subject, throwError } from 'rxjs';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { ApiService } from '../../../core/services/api.service';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';
import { MerchantInventoryMovementsComponent } from './merchant-inventory-movements.component';

describe('Inventory movement browsing', () => {
  let component: MerchantInventoryMovementsComponent; let api: jasmine.SpyObj<ApiService>; let router: jasmine.SpyObj<Router>;
  let params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  beforeEach(() => {
    api=jasmine.createSpyObj('ApiService',['get']); router=jasmine.createSpyObj('Router',['navigate']);
    params=new BehaviorSubject(convertToParamMap({page:'2',productId:'101',variantId:'1001',search:'Red',kind:'OrderDeducted'}));
    api.get.and.returnValue(of({items:[],totalCount:45,page:2,pageSize:20}));
    component=new MerchantInventoryMovementsComponent(api,{queryParamMap:params} as unknown as ActivatedRoute,router,{} as MerchantAccessService);
  });
  afterEach(()=>component.ngOnDestroy());
  it('restores product/variant/type filters and sends them with the server page',()=>{
    component.ngOnInit(); expect(api.get).toHaveBeenCalledWith('merchant/inventory/movements',jasmine.objectContaining({page:2,productId:101,variantId:1001,search:'Red',kind:'OrderDeducted'}));
    expect(component.totalPages).toBe(3); component.goToPage(3);
    expect(router.navigate).toHaveBeenCalledWith([],jasmine.objectContaining({queryParamsHandling:'merge',queryParams:{page:3,pageSize:20}}));
    component.clearFilters(); expect(router.navigate).toHaveBeenCalledWith([],jasmine.objectContaining({queryParams:jasmine.objectContaining({page:1,productId:null,variantId:null,kind:null,search:null})}));
  });
  it('does not replace a newer page with a stale response and reports failure distinctly',()=>{
    const pending=new Subject<any>();api.get.and.returnValue(pending);component.ngOnInit();
    api.get.and.returnValue(throwError(()=>new Error('offline')));params.next(convertToParamMap({page:'3'}));
    pending.next({items:[{id:'stale'}],totalCount:1});expect(component.rows).toEqual([]);expect(component.error).toBeTruthy();expect(component.loading).toBeFalse();
  });
  it('rejects reversed dates without navigation',()=>{
    component.filters.fromDate='2026-11-17';component.filters.toDate='2026-11-16';component.applyFilters();expect(component.filterError).toBeTruthy();expect(router.navigate).not.toHaveBeenCalled();
  });
});
