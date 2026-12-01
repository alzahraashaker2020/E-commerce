import { Component, Input, OnChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { LocalDatePipe } from '../../../core/i18n/format.pipe';
import { StoreCurrencyPipe } from '../../../core/pipes/store-currency.pipe';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';

interface ShippingEvent { id:string;kind:string;amount:number;fees:number;reference:string;notes:string;reversesEventId:string;carrierName:string;trackingNumber:string;shippingCost:number;actor:string;createdAtUtc:string; }
interface ShippingView {version:number;carrierName:string;trackingNumber:string;shippingCost:number;canRecordFailure:boolean;canCollect:boolean;expected:number;collected:number;remitted:number;fees:number;netReceived:number;customerOutstanding:number;carrierOutstanding:number;events:ShippingEvent[];}
interface ShippingCommand {version:number;requestKey:string;action:string;carrierName?:string;trackingNumber?:string;shippingCost?:number;amount?:number;fees?:number;reference?:string;notes?:string;reversesEventId?:string;}
@Component({standalone:true,selector:'app-order-shipping',imports:[CommonModule,FormsModule,TranslatePipe,LocalDatePipe,StoreCurrencyPipe],templateUrl:'./order-shipping.component.html',styleUrl:'./order-shipping.component.css'})
export class OrderShippingComponent implements OnChanges {
  @Input() orderId=0; @Input() currency=''; @Input() orderStatus='';
  data:ShippingView|null=null;loading=false;busy=false;error='';success='';
  carrierName='';trackingNumber='';shippingCost=0;failureReason='';amount=0;fees=0;reference='';notes='';action='Collect';
  private pending?:ShippingCommand; private pendingSignature='';
  constructor(private api:ApiService, public access:MerchantAccessService){}
  ngOnChanges():void{if(this.orderId)this.load();}
  load():void{
    this.loading=true;
    this.api.get<ShippingView>(`merchant/orders/${this.orderId}/shipping`).subscribe({next:d=>{this.accept(d);this.loading=false;},error:()=>{this.error='Could not load shipping data.';this.loading=false;}});
  }
  private accept(d:ShippingView):void{this.data=d;this.carrierName=d.carrierName;this.trackingNumber=d.trackingNumber;this.shippingCost=d.shippingCost;}
  saveShipment():void{this.send('Shipment',{carrierName:this.carrierName,trackingNumber:this.trackingNumber,shippingCost:this.shippingCost});}
  recordFailure():void{this.send('DeliveryFailed',{notes:this.failureReason});}
  recordMoney():void{this.send(this.action,{amount:this.amount,fees:this.action==='Remit'?this.fees:0,reference:this.reference,notes:this.notes});}
  reverse(event:ShippingEvent):void{this.send('Reverse',{reference:this.reference,notes:this.notes,reversesEventId:event.id});}
  reversible(event:ShippingEvent):boolean{return ['Collect','Remit','Direct'].includes(event.kind)&&!this.data?.events.some(e=>e.reversesEventId===event.id);}
  label(kind:string):string{return ({Shipment:'Shipping details updated',DeliveryFailed:'Delivery failed',Collect:'Customer collection',Remit:'Carrier remittance',Direct:'Direct collection',ReverseCollect:'Collection reversal',ReverseRemit:'Remittance reversal',ReverseDirect:'Direct collection reversal'} as Record<string,string>)[kind]||kind;}
  private send(action:string,fields:Partial<ShippingCommand>):void{
    if(this.busy||!this.data)return;
    const base={version:this.data.version,action,...fields};const signature=JSON.stringify({action,...fields});
    if(!this.pending||this.pendingSignature!==signature){this.pending={...base,requestKey:crypto.randomUUID()};this.pendingSignature=signature;}
    this.busy=true;this.error='';this.success='';
    this.api.post<ShippingView>(`merchant/orders/${this.orderId}/shipping`,this.pending).subscribe({
      next:d=>{this.accept(d);this.busy=false;this.pending=undefined;this.success='Shipping entry saved.';this.failureReason='';this.amount=0;this.fees=0;this.reference='';this.notes='';},
      error:e=>{this.busy=false;this.error=e?.error?.message||'Could not save shipping data. Retry the same action safely.';if(e.status===400)this.pending=undefined;if(e.status===409){this.pending=undefined;this.load();}}
    });
  }
}
