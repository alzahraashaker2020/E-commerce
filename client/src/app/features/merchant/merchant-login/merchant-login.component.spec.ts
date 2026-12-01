import {TestBed} from '@angular/core/testing';
import {of, throwError} from 'rxjs';
import {RuntimeService} from '../../../core/services/runtime.service';
import {MerchantLoginComponent} from './merchant-login.component';

describe('Merchant credential entry',()=>{
 function setup(platform:boolean){
  TestBed.configureTestingModule({providers:[{provide:RuntimeService,useValue:{isPlatformHost:platform}}]});
  const auth=jasmine.createSpyObj('auth',['login','handoff']);auth.login.and.returnValue(of({}));
  const api=jasmine.createSpyObj('api',['post']);api.post.and.returnValue(of({stores:[{name:'Alpha',host:'alpha.localhost',code:'opaque-code'}]}));
  const router=jasmine.createSpyObj('router',['navigateByUrl']);
  const c=TestBed.runInInjectionContext(()=>new MerchantLoginComponent(auth,router,{snapshot:{queryParamMap:{get:()=>null}}} as any,api));
  return {c,api,auth,router};
 }
 it('authenticates credentials on platform and selects its verified store',()=>{
  const {c,api,auth}=setup(true);spyOn(c,'chooseStore');c.username=' owner@example.invalid ';c.password='Fixture123';c.login();
  expect(api.post).toHaveBeenCalledWith('platform/merchant-entry',{username:'owner@example.invalid',password:'Fixture123'});
  expect(auth.login).not.toHaveBeenCalled();expect(c.chooseStore).toHaveBeenCalledWith(jasmine.objectContaining({host:'alpha.localhost'}));expect(c.password).toBe('');
 });
 it('offers verified choices when more than one store matches',()=>{
  const {c,api}=setup(true);spyOn(c,'chooseStore');api.post.and.returnValue(of({stores:[{host:'a.localhost'},{host:'b.localhost'}]}));c.username='owner';c.password='Fixture123';c.login();expect(c.stores.length).toBe(2);expect(c.chooseStore).not.toHaveBeenCalled();
 });
 it('uses tenant authentication directly on store and standalone hosts',()=>{
  const {c,api,auth,router}=setup(false);c.username='owner';c.password='Fixture123';c.login();expect(auth.login).toHaveBeenCalled();expect(api.post).not.toHaveBeenCalled();expect(router.navigateByUrl).toHaveBeenCalledWith('/merchant/dashboard');
 });
 it('shows an availability error and permits retry',()=>{
  const {c,api}=setup(true);api.post.and.returnValue(throwError(()=>({status:503})));c.username='owner';c.password='Fixture123';c.login();expect(c.submitting).toBeFalse();expect(c.error).toContain('temporarily unavailable');
 });
});
