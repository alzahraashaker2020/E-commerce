import {BehaviorSubject,of,Subject,throwError} from 'rxjs';
import {ActivatedRoute,convertToParamMap,Router} from '@angular/router';
import {ApiService} from '../../../core/services/api.service';
import {CustomerProfileComponent} from './customer-profile.component';
describe('Customer profile navigation and private notes',()=>{
 let api:jasmine.SpyObj<ApiService>,router:jasmine.SpyObj<Router>,c:CustomerProfileComponent,params:BehaviorSubject<ReturnType<typeof convertToParamMap>>,query:BehaviorSubject<ReturnType<typeof convertToParamMap>>;
 const profile={customer:{id:7,fullName:'Buyer'},purchases:null,canViewOrders:false,canViewReturns:false,canManageNotes:false};
 beforeEach(()=>{api=jasmine.createSpyObj('ApiService',['get','post']);router=jasmine.createSpyObj('Router',['navigate']);params=new BehaviorSubject(convertToParamMap({id:'7'}));query=new BehaviorSubject(convertToParamMap({tab:'orders',page:'2'}));c=new CustomerProfileComponent(api,{paramMap:params,queryParamMap:query} as unknown as ActivatedRoute,router);api.get.and.callFake((path:string):any=>of(path==='merchant/customers/7'?profile:{items:[],totalCount:25}));});
 afterEach(()=>c.ngOnDestroy());
 it('does not fetch restricted order or return sections and cannot write notes without permission',()=>{
  c.ngOnInit();expect(c.tab).toBe('notes');expect(api.get).not.toHaveBeenCalledWith('merchant/customers/7/orders',jasmine.anything());c.draft='Private note';c.addNote();expect(api.post).not.toHaveBeenCalled();
 });
 it('restores allowed section/page and preserves URL parameters on pagination',()=>{
  api.get.and.callFake((path:string):any=>of(path==='merchant/customers/7'?{...profile,canViewOrders:true}:{items:[],totalCount:45}));c.ngOnInit();expect(api.get).toHaveBeenCalledWith('merchant/customers/7/orders',{page:2,pageSize:20});c.go(3);expect(router.navigate).toHaveBeenCalledWith([],jasmine.objectContaining({queryParamsHandling:'merge',queryParams:{tab:'orders',page:3,pageSize:20}}));
 });
 it('keeps note text and replay key after uncertain save, blocks double submit, then clears on success',()=>{
  query.next(convertToParamMap({tab:'notes'}));api.get.and.callFake((path:string):any=>of(path==='merchant/customers/7'?{...profile,canManageNotes:true}:{items:[],totalCount:0}));c.ngOnInit();c.draft=' Follow up ';
  api.post.and.returnValue(throwError(()=>new Error('offline')));c.addNote();const first=api.post.calls.mostRecent().args[1];expect(c.draft).toBe(' Follow up ');expect(c.noteError).toBeTruthy();
  const request=new Subject<any>();api.post.and.returnValue(request);c.addNote();c.addNote();expect(api.post.calls.count()).toBe(2);expect(api.post.calls.mostRecent().args[1]).toEqual(first);request.next({id:'saved'});expect(c.draft).toBe('');expect(c.saving).toBeFalse();
 });
 it('discards older profile responses and clears notes when navigating to a different customer',()=>{
  const old=new Subject<any>();api.get.and.returnValue(old);c.ngOnInit();api.get.and.returnValue(throwError(()=>({status:404})));c.draft='Old customer';params.next(convertToParamMap({id:'8'}));old.next({...profile,canManageNotes:true});expect(c.profile).toBeNull();expect(c.draft).toBe('');expect(c.error).toBe('Customer not found.');expect(c.loading).toBeFalse();
 });
});
