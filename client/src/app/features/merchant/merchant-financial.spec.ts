import { BehaviorSubject,of,Subject,throwError } from 'rxjs';
import { ActivatedRoute,convertToParamMap,Router } from '@angular/router';
import {ApiService} from '../../core/services/api.service';
import {MerchantAccessService} from '../../core/services/merchant-access.service';
import {MerchantCostsComponent} from './merchant-costs.component';
import {MerchantProfitabilityComponent} from './merchant-profitability.component';

describe('Merchant financial screens',()=>{
  let api:jasmine.SpyObj<ApiService>,router:jasmine.SpyObj<Router>,access:MerchantAccessService;
  let params:BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  beforeEach(()=>{api=jasmine.createSpyObj('ApiService',['get','put']);router=jasmine.createSpyObj('Router',['navigate']);access=new MerchantAccessService(api);params=new BehaviorSubject(convertToParamMap({}));});
  const row={productId:11,variantId:12,productName:'Shirt',variantLabel:'M / Red',sku:'SHIRT',isActive:true,sellingPrice:100,unitCost:0,costCurrencyCode:'EGP',version:3};
  function costs(){api.get.and.returnValue(of({items:[row],totalCount:1,storeCurrency:'EGP'}));return new MerchantCostsComponent(api,{queryParamMap:params} as unknown as ActivatedRoute,router,access);}
  it('preserves explicit zero, exact variant and revision, but blocks writes for cost readers',()=>{
    const c=costs();access.session={isOwner:false,username:'reader',roleName:'Costs',permissions:['costs.view']};c.ngOnInit();expect(c.rows[0].editCost).toBe(0);
    c.rows[0].editCost=30;c.rows[0].dirty=true;c.save(c.rows[0]);expect(api.put).not.toHaveBeenCalled();
    access.session.permissions.push('costs.manage');api.put.and.returnValue(of({}));c.save(c.rows[0]);
    expect(api.put).toHaveBeenCalledWith('merchant/product-costs/11',{variantId:12,unitCost:30,currencyCode:'EGP',version:3});c.ngOnDestroy();
  });
  it('does not silently convert foreign cost or submit an unchanged row',()=>{
    const c=costs();api.get.and.returnValue(of({items:[{...row,unitCost:40,costCurrencyCode:'USD'}],totalCount:1,storeCurrency:'EGP'}));access.session={isOwner:true,username:'owner',roleName:'Owner',permissions:[]};c.ngOnInit();
    expect(c.rows[0].editCost).toBeNull();expect(c.rows[0].unitCost).toBe(40);c.save(c.rows[0]);expect(api.put).not.toHaveBeenCalled();c.ngOnDestroy();
  });
  it('keeps cost drafts on a conflict and distinguishes load failure from empty data',()=>{
    const c=costs();access.session={isOwner:true,username:'owner',roleName:'Owner',permissions:[]};c.ngOnInit();c.rows[0].editCost=25;c.rows[0].dirty=true;
    api.put.and.returnValue(throwError(()=>({error:{message:'Cost changed. Reload before saving.'}})));c.save(c.rows[0]);expect(c.rows[0].editCost).toBe(25);expect(c.error).toBeTruthy();expect(c.loadFailed).toBeFalse();
    api.get.and.returnValue(throwError(()=>new Error('offline')));c.load();expect(c.loadFailed).toBeTrue();expect(c.rows).toEqual([]);c.ngOnDestroy();
  });
  it('restores profitability currency and dates and rejects reversed ranges',()=>{
    params.next(convertToParamMap({page:'2',currency:'USD',fromDate:'2026-10-01',toDate:'2026-11-17',search:'ORD'}));api.get.and.returnValue(of({items:[],totalCount:30,currencyCode:'USD'}));
    const c=new MerchantProfitabilityComponent(api,{queryParamMap:params} as unknown as ActivatedRoute,router,access);c.ngOnInit();
    expect(api.get).toHaveBeenCalledWith('merchant/profitability',jasmine.objectContaining({page:2,currency:'USD',fromDate:'2026-10-01',toDate:'2026-11-17',search:'ORD'}));
    c.go(1,50);expect(router.navigate).toHaveBeenCalledWith([],jasmine.objectContaining({queryParams:{page:1,pageSize:50}}));router.navigate.calls.reset();
    c.filters.fromDate='2026-12-01';c.apply();expect(c.filterError).toBeTruthy();expect(router.navigate).not.toHaveBeenCalled();c.ngOnDestroy();
  });
  it('ignores stale report responses after a newer filter fails',()=>{
    const pending=new Subject<any>();api.get.and.returnValue(pending);const c=new MerchantProfitabilityComponent(api,{queryParamMap:params} as unknown as ActivatedRoute,router,access);c.ngOnInit();
    api.get.and.returnValue(throwError(()=>new Error('offline')));params.next(convertToParamMap({search:'NEW'}));pending.next({items:[{id:1}],totalCount:1});expect(c.report).toBeNull();expect(c.error).toBeTruthy();c.ngOnDestroy();
  });
  it('separates catalog, current cost and profitability permissions and gives finance-only staff a landing page',async()=>{
    api.get.and.returnValue(of({isOwner:false,username:'analyst',roleName:'Analyst',permissions:['profitability.view']}));await access.load();expect(access.routeAllowed('profitability')).toBeTrue();expect(access.routeAllowed('costs')).toBeFalse();expect(access.routeAllowed('products')).toBeFalse();expect(access.landing).toBe('/merchant/profitability');
  });
});
