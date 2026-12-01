import {TestBed} from '@angular/core/testing';
import {of} from 'rxjs';
import {MerchantReturnsComponent} from './merchant-returns.component';
import {MerchantAccessService} from '../../core/services/merchant-access.service';

describe('Merchant return decision guidance',()=>{
 function setup(){
  TestBed.configureTestingModule({providers:[{provide:MerchantAccessService,useValue:{can:()=>true}}]});
  const api=jasmine.createSpyObj('api',['get','post']);api.get.and.returnValue(of([]));api.post.and.returnValue(of({}));
  return {api,component:TestBed.runInInjectionContext(()=>new MerchantReturnsComponent(api))};
 }
 it('explains mandatory notes before sending any decision',()=>{
  const {api,component}=setup();const row:any={id:'fixture',version:1,editNotes:'  '};component.act(row,'Approve');
  expect(api.post).not.toHaveBeenCalled();expect(row.validation).toContain('note');expect(component.busy).toBeFalse();
 });
 it('does not send an over-cap refund or a positive refund without its reference',()=>{
  const {api,component}=setup();const row:any={id:'fixture',version:1,editNotes:'Inspected',maxRefund:125,amount:126,reference:'receipt'};
  component.act(row,'RecordRefund');expect(api.post).not.toHaveBeenCalled();row.amount=125;row.reference='';component.act(row,'RecordRefund');expect(api.post).not.toHaveBeenCalled();expect(row.validation).toBeTruthy();
 });
 it('preserves the current API version and inspected quantity behavior',()=>{
  const {api,component}=setup();component.act({id:'fixture',version:7,editNotes:'Suitable for resale',restore:true},'Receive');
  expect(api.post).toHaveBeenCalledWith('merchant/returns/fixture/actions',jasmine.objectContaining({version:7,notes:'Suitable for resale',restock:true}));
 });
});
