import {StorefrontService} from './storefront.service';
describe('Store page link placement',()=>{
 for(const placement of ['header','footer','both',undefined])it('respects '+placement+' and never exposes draft pages',()=>{
  const service=Object.create(StorefrontService.prototype) as StorefrontService;
  service.content={pageLinksPlacement:placement,pages:[{slug:'about',title:'Public',isPublished:true},{slug:'privacy',title:'Private',isPublished:false}]} as any;
  expect(service.headerPages.length).toBe(placement==='header'||placement==='both'?1:0);
  expect(service.footerPages.length).toBe(placement==='header'?0:1);
 });
});
