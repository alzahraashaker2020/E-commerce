import {BehaviorSubject,of,Subject,throwError} from 'rxjs';
import {convertToParamMap} from '@angular/router';
import {FormControl,Validators} from '@angular/forms';
import {ApiService} from '../../core/services/api.service';
import {MerchantStorefrontComponent} from './merchant-storefront.component';
describe('Store settings/content/theme draft editor',()=>{
 let api:jasmine.SpyObj<ApiService>,c:MerchantStorefrontComponent,query:BehaviorSubject<ReturnType<typeof convertToParamMap>>,storefront:any,router:any;
 beforeEach(()=>{
  api=jasmine.createSpyObj('ApiService',['get','put']);query=new BehaviorSubject(convertToParamMap({tab:'themes'}));storefront={reload:jasmine.createSpy('reload')};router={navigate:jasmine.createSpy('navigate')};
  api.get.and.callFake((path:string):any=>of(path==='merchant/storefront'?{version:3,theme:'kids',brandName:'Brand',primaryColor:'#426fb0',pages:[],translations:{Original:'ترجمة'},sections:[{title:'Existing',productIds:[7]}],merchandising:[],navigation:[],promotions:[],categories:[],ages:[],banners:[],benefits:[]}:{categories:[{id:1,name:'Category'}],products:[{id:7,name:'Product'}]}));
  c=new MerchantStorefrontComponent(api,{} as any,storefront,{store:{},refreshStore:()=>Promise.resolve()} as any,{queryParamMap:query} as any,router,{can:()=>true} as any);c.ngOnInit();
 });
 afterEach(()=>c.ngOnDestroy());
 it('keeps content and translations when switching themes and tabs',()=>{
  const sections=c.content.sections;c.chooseTheme(c.themes[2]);c.palette('#173f3f','#a4b678','#f6f7f0','#183d3d');query.next(convertToParamMap({tab:'content'}));
  expect(c.tab).toBe('content');expect(c.content.sections).toBe(sections);expect(c.content.translations.Original).toBe('ترجمة');expect(c.content.theme).toBe('boutique');expect(storefront.reload).not.toHaveBeenCalled();
 });
 it('adds bounded draft pages and never publishes automatically',()=>{
  for(let i=0;i<7;i++)c.addPage();expect(c.content.pages.length).toBe(5);expect(c.content.pages.every((p:any)=>p.isPublished===false)).toBeTrue();expect(new Set(c.content.pages.map((p:any)=>p.slug)).size).toBe(5);
 });
 it('preserves every draft field/version on a conflict and blocks double saves',()=>{
  const request=new Subject<any>();api.put.and.returnValue(request);c.content.pages=[{slug:'about',title:'Draft',body:'Unsaved',isPublished:false}];c.save();c.save();expect(api.put).toHaveBeenCalledTimes(1);
  request.error({error:{message:'Storefront changed. Reload before saving.'}});expect(c.content.version).toBe(3);expect(c.content.pages[0].body).toBe('Unsaved');expect(c.saving).toBeFalse();expect(c.error).toContain('Storefront changed');expect(storefront.reload).not.toHaveBeenCalled();
 });
 it('only discards the local draft when reload is explicitly confirmed',()=>{
  const confirm=spyOn(window,'confirm').and.returnValue(false);c.content.brandName='Unsaved';const calls=api.get.calls.count();c.reload('Discard?');expect(c.content.brandName).toBe('Unsaved');expect(api.get.calls.count()).toBe(calls);
  confirm.and.returnValue(true);c.reload('Discard?');expect(c.content.brandName).toBe('Brand');
 });
 it('points to invalid content fields instead of silently disabling save',()=>{
  c.content.sections[0].title='';const control=new FormControl('',Validators.required);
  c.save({controls:{sections0title:control}} as any);
  expect(api.put).not.toHaveBeenCalled();expect(control.touched).toBeTrue();expect(c.issues[0].tab).toBe('content');expect(c.issues[0].name).toBe('sections0title');
 });
 it('requires images only for existing photo items and lets the merchant remove unused rows',()=>{
  c.content.categories=[{label:'Category',imageUrl:''}];expect(c.validate()).toBeFalse();expect(c.issues[0].message).toContain('Upload');c.content.categories=[];expect(c.validate()).toBeTrue();
 });
 it('keeps visibility attached to the same content after moving or removing sections',()=>{
  c.content.sections=[{title:'First',productIds:[]},{title:'Second',productIds:[]}];c.content.homeLayout=[{key:'section0',visible:false},{key:'section1',visible:true}];
  c.move(c.content.sections,0,1);expect(c.layout[0].key).toBe('section1');expect(c.content.sections[1].title).toBe('First');
  c.removeRow({key:'sections'},0);expect(c.layout.length).toBe(1);expect(c.layout[0]).toEqual({key:'section0',visible:false});
 });
 it('applies a template without erasing content and preserves explicit hidden sections',()=>{
  c.content.homeLayout=[{key:'benefits',visible:false}];c.chooseTheme(c.themes[2]);
  expect(c.layout[0].key).toBe('banner0');expect(c.layout.find(b=>b.key==='benefits').visible).toBeFalse();expect(c.content.sections[0].productIds).toEqual([7]);expect(c.content.useCustomColors).toBeFalse();
  const first=c.layout[0];c.move(c.layout,0,1);expect(c.layout[1]).toBe(first);
 });
});
