import {of,throwError,Subject} from 'rxjs';
import {ApiService} from '../../../core/services/api.service';
import {MerchantProductImportComponent} from './merchant-product-import.component';
describe('Catalog import confirmation',()=>{
 let api:jasmine.SpyObj<ApiService>,c:MerchantProductImportComponent;
 beforeEach(()=>{api=jasmine.createSpyObj('ApiService',['get','post']);c=new MerchantProductImportComponent(api);api.get.and.returnValue(of({headers:[],currencyCode:'EGP',categories:[],sizes:[],colors:[],maxRows:200,maxProducts:100}));c.ngOnInit();c.csv='header\nrow';c.requestKey='same-key';});
 afterEach(()=>c.ngOnDestroy());
 it('does not commit without a valid server preview',()=>{c.commit();expect(api.post).not.toHaveBeenCalled();});
 it('sends exactly the previewed content and stable key, preserving them after uncertain failure',()=>{
  api.post.and.returnValue(of({hash:'HASH',canImport:true,errors:[],products:[]}));c.check();
  api.post.and.returnValue(throwError(()=>new Error('offline')));c.commit();c.commit();
  expect(api.post).toHaveBeenCalledWith('merchant/catalog-import/commit',{csv:'header\nrow',currencyCode:'EGP',previewHash:'HASH',requestKey:'same-key'});expect(c.requestKey).toBe('same-key');expect(c.preview?.canImport).toBeTrue();expect(c.error).toBeTruthy();
 });
 it('blocks double submit and prevents another save after success',()=>{
  c.preview={hash:'HASH',canImport:true} as any;const pending=new Subject<any>();api.post.and.returnValue(pending);c.commit();c.commit();expect(api.post).toHaveBeenCalledTimes(1);pending.next({createdCount:2,productIds:[1,2]});c.commit();expect(api.post).toHaveBeenCalledTimes(1);
 });
 it('invalidates old preview when a new file is chosen',async()=>{
  c.preview={canImport:true} as any;const input={files:[new File(['abc'],'bad.xlsx')],value:'file'};await c.choose({target:input} as any);expect(c.preview).toBeNull();expect(c.csv).toBe('');expect(c.requestKey).toBe('');expect(c.error).toBeTruthy();
 });
 it('displays server revalidation errors and blocks commit',()=>{
  c.preview={hash:'HASH',canImport:true} as any;api.post.and.returnValue(throwError(()=>({error:{message:'Changed',data:{canImport:false,errors:[{row:2,message:'Duplicate'}]}}})));c.commit();expect(c.preview?.canImport).toBeFalse();api.post.calls.reset();c.commit();expect(api.post).not.toHaveBeenCalled();
 });
});
