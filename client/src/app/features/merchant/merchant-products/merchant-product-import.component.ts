import {Component,OnDestroy,OnInit} from '@angular/core';
import {CommonModule} from '@angular/common';
import {RouterLink} from '@angular/router';
import {Subscription} from 'rxjs';
import {ApiService} from '../../../core/services/api.service';
import {TranslatePipe} from '../../../core/i18n/translate.pipe';
import {StoreCurrencyPipe} from '../../../core/pipes/store-currency.pipe';
interface Lookup{id:number;name:string;}
interface ImportInfo{headers:string[];currencyCode:string;categories:Lookup[];sizes:Lookup[];colors:Lookup[];maxRows:number;maxProducts:number;}
interface Preview{hash:string;currencyCode:string;rowCount:number;canImport:boolean;errors:{row:number;message:string}[];products:{key:string;rows:number[];product:{name:string;brand:string;categoryId:number;basePrice:number;stockQuantity:number;hasVariants:boolean;imageUrls:string[];variants:{sizeId:number|null;colorId:number|null;sku:string|null;price:number;stockQuantity:number;imageUrls:string[]}[]}}[];}
@Component({standalone:true,imports:[CommonModule,RouterLink,TranslatePipe,StoreCurrencyPipe],templateUrl:'./merchant-product-import.component.html',styleUrl:'./merchant-product-import.component.css'})
export class MerchantProductImportComponent implements OnInit,OnDestroy{
  info:ImportInfo|null=null;preview:Preview|null=null;saved:{createdCount:number;productIds:number[]}|null=null;
  loading=false;busy=false;error='';fileName='';csv='';requestKey='';private request?:Subscription;private generation=0;
  constructor(private api:ApiService){}
  ngOnInit():void{this.load();}ngOnDestroy():void{this.generation++;this.request?.unsubscribe();}
  load():void{this.loading=true;this.error='';this.request=this.api.get<ImportInfo>('merchant/catalog-import').subscribe({next:r=>{this.info=r;this.loading=false;},error:()=>{this.loading=false;this.error='Could not load import settings.';}});}
  name(list:Lookup[],id:number|null):string{return id===null?'—':list.find(x=>x.id===id)?.name||String(id);}
  template():void{
    if(!this.info?.categories.length)return;
    const c=this.info.categories[0].id,s=this.info.sizes[0]?.id??'',color=this.info.colors[0]?.id??'';
    const rows:unknown[][]=[this.info.headers,['sample-product','Sample product',c,100,0,'','','','','','','']];
    if(s||color)rows.push(['sample-variant','Sample variant product',c,150,0,s,color,'SAMPLE-SKU',150,'','','']);
    const csv='\uFEFF'+rows.map(r=>r.map(v=>'"'+String(v).replace(/"/g,'""')+'"').join(',')).join('\r\n')+'\r\n';
    const url=URL.createObjectURL(new Blob([csv],{type:'text/csv;charset=utf-8'})),a=document.createElement('a');a.href=url;a.download='product-import-template.csv';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);
  }
  async choose(event:Event):Promise<void>{
    if(this.busy)return;const input=event.target as HTMLInputElement,file=input.files?.[0];const generation=++this.generation;
    this.preview=null;this.saved=null;this.csv='';this.fileName='';this.error='';this.requestKey='';
    if(!file)return;if(!/\.csv$/i.test(file.name)||file.size>1024*1024||file.size===0){this.error='Upload a nonempty CSV file up to 1 MB.';input.value='';return;}
    try{const csv=new TextDecoder('utf-8',{fatal:true}).decode(await file.arrayBuffer());if(generation!==this.generation)return;this.csv=csv;this.fileName=file.name;this.requestKey=crypto.randomUUID();}
    catch{if(generation===this.generation)this.error='Save the CSV file using UTF-8 encoding.';}
    finally{input.value='';}
  }
  check():void{
    if(this.busy||!this.csv||!this.info||this.saved)return;this.busy=true;this.error='';this.preview=null;
    this.request=this.api.post<Preview>('merchant/catalog-import/preview',{csv:this.csv,currencyCode:this.info.currencyCode}).subscribe({next:r=>{this.preview=r;this.busy=false;},error:e=>{this.busy=false;this.error=e?.error?.message||'Could not preview the file.';}});
  }
  commit():void{
    if(this.busy||!this.preview?.canImport||!this.info||this.saved)return;this.busy=true;this.error='';
    this.request=this.api.post<{createdCount:number;productIds:number[]}>('merchant/catalog-import/commit',{csv:this.csv,currencyCode:this.info.currencyCode,previewHash:this.preview.hash,requestKey:this.requestKey}).subscribe({next:r=>{this.saved=r;this.busy=false;},error:e=>{this.busy=false;this.error=e?.error?.message||'Import could not be confirmed. Retry with the same file.';if(e?.error?.data?.errors)this.preview=e.error.data;}});
  }
}
