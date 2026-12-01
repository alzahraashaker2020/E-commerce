import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { MerchantAccessService } from '../../core/services/merchant-access.service';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { StoreCurrencyPipe } from '../../core/pipes/store-currency.pipe';

export interface CostRow { productId:number;variantId:number|null;productName:string;variantLabel:string;sku:string;isActive:boolean;sellingPrice:number;unitCost:number|null;costCurrencyCode:string|null;version:number;editCost:number|null;dirty:boolean; }
interface CostPage {items:CostRow[];totalCount:number;page:number;pageSize:number;storeCurrency:string;}
@Component({standalone:true,imports:[CommonModule,FormsModule,TranslatePipe,StoreCurrencyPipe],templateUrl:'./merchant-costs.component.html',styleUrl:'./merchant-financial.css'})
export class MerchantCostsComponent implements OnInit,OnDestroy {
  rows:CostRow[]=[];loading=false;busy=false;loadFailed=false;error='';notice='';search='';private appliedSearch='';storeCurrency='';page=1;pageSize=20;totalCount=0;productId:number|null=null;
  private request?:Subscription;private routeRequest?:Subscription;
  constructor(private api:ApiService,private route:ActivatedRoute,private router:Router,public access:MerchantAccessService){}
  get pages():number{return Math.max(1,Math.ceil(this.totalCount/this.pageSize));}
  get hasFilters():boolean{return !!this.appliedSearch||!!this.productId;}
  ngOnInit():void{this.routeRequest=this.route.queryParamMap.subscribe(p=>{const page=Number(p.get('page')),size=Number(p.get('pageSize')),product=Number(p.get('productId'));this.page=Number.isSafeInteger(page)&&page>0?page:1;this.pageSize=[20,50,100].includes(size)?size:20;this.productId=Number.isSafeInteger(product)&&product>0?product:null;this.search=this.appliedSearch=(p.get('search')||'').slice(0,100);this.load();});}
  ngOnDestroy():void{this.routeRequest?.unsubscribe();this.request?.unsubscribe();}
  apply():void{this.router.navigate([],{relativeTo:this.route,queryParamsHandling:'merge',queryParams:{page:1,search:this.search.trim()||null,productId:this.productId}});}
  clear():void{this.search='';this.productId=null;this.apply();}
  go(page:number,size=this.pageSize):void{if(this.loading||this.busy||page<1)return;this.router.navigate([],{relativeTo:this.route,queryParamsHandling:'merge',queryParams:{page,pageSize:size}});}
  load():void{this.request?.unsubscribe();this.loading=true;this.loadFailed=false;this.error='';this.request=this.api.get<CostPage>('merchant/product-costs',{page:this.page,pageSize:this.pageSize,search:this.appliedSearch||undefined,productId:this.productId}).subscribe({next:d=>{this.storeCurrency=d.storeCurrency;this.rows=d.items.map(r=>({...r,editCost:r.costCurrencyCode===d.storeCurrency?r.unitCost:null,dirty:false}));this.totalCount=d.totalCount;this.loading=false;if(this.page>this.pages)this.go(this.pages);},error:e=>{this.rows=[];this.totalCount=0;this.loading=false;this.loadFailed=true;this.error=e?.error?.message||'Could not load product costs.';}});}
  save(row:CostRow):void{if(this.busy||!this.access.can('costs.manage')||!row.dirty)return;this.busy=true;this.error='';this.notice='';this.api.put('merchant/product-costs/'+row.productId,{variantId:row.variantId,unitCost:row.editCost,currencyCode:this.storeCurrency,version:row.version}).subscribe({next:()=>{this.busy=false;this.notice='Cost saved. Existing order cost snapshots were not changed.';this.load();},error:e=>{this.busy=false;this.error=e?.error?.message||'Could not save cost.';}});}
}
