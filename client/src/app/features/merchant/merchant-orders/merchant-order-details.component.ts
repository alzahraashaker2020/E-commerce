import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { LocalDatePipe } from '../../../core/i18n/format.pipe';
import { StoreCurrencyPipe } from '../../../core/pipes/store-currency.pipe';
import { ImageUrlPipe } from '../../../core/pipes/image-url.pipe';
import { OrderShippingComponent } from './order-shipping.component';
import { OrderDispatchComponent } from './order-dispatch.component';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';

interface OrderLine { id:number; name:string; size:string|null; color:string|null; imageUrl:string|null; quantity:number; unitPrice:number; lineTotal:number; }
interface StatusEvent { id:string; fromStatus:string; toStatus:string; changedAtUtc:string; }
interface OrderDetails {
  id:number; orderNumber:string; placedAt:string; status:string; statusId:number|null;
  customerName:string; email:string; contactPhone:string; addressLine1:string; addressLine2:string|null;
  city:string; stateRegion:string; postalCode:string; country:string; currencyCode:string;
  subtotal:number; discountTotal:number; tax:number; shippingTotal:number; total:number;
  paymentMethod:string; paymentStatus:string; items:OrderLine[]; history:StatusEvent[];
}
@Component({
  standalone:true, selector:'app-merchant-order-details',
  imports:[OrderDispatchComponent,OrderShippingComponent, CommonModule, RouterLink, FormsModule, TranslatePipe, LocalDatePipe, StoreCurrencyPipe, ImageUrlPipe],
  templateUrl:'./merchant-order-details.component.html', styleUrl:'./merchant-order-details.component.css'
})
export class MerchantOrderDetailsComponent implements OnInit {
  order:OrderDetails|null=null; loading=true; saving=false; error=''; statuses:{id:number;name:string;isActive:boolean}[]=[];
  private id=0;
  constructor(private api:ApiService, private route:ActivatedRoute, public access:MerchantAccessService) {}
  ngOnInit():void {
    this.id=Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isSafeInteger(this.id)||this.id<=0) { this.loading=false; this.error='Order not found'; return; }
    this.api.get<typeof this.statuses>('merchant/order-statuses').subscribe({next:rows=>this.statuses=rows});
    this.load();
  }
  load():void {
    this.loading=true;
    this.api.get<OrderDetails>(`merchant/orders/${this.id}`).subscribe({
      next:o=>{this.order=o;this.loading=false;},
      error:()=>{this.order=null;this.error='Could not load order details.';this.loading=false;}
    });
  }
  changeStatus(statusId:number):void {
    if(this.saving)return;
    this.saving=true;this.error='';
    this.api.put(`merchant/orders/${this.id}/status`,{statusId}).subscribe({
      next:()=>{this.saving=false;this.load();},
      error:e=>{this.saving=false;this.error=e?.error?.message||'Status update failed.';this.load();}
    });
  }
  print():void { window.print(); }
}
