import {Component} from '@angular/core';import {CommonModule} from '@angular/common';import {FormsModule} from '@angular/forms';import {ApiService} from '../../core/services/api.service';import {TranslatePipe} from '../../core/i18n/translate.pipe';import {StoreCurrencyPipe} from '../../core/pipes/store-currency.pipe';import {LocalDatePipe} from '../../core/i18n/format.pipe';
import {carrierStateLabel,carrierActionLabel} from '../../core/models/carrier.models';
@Component({standalone:true,imports:[CommonModule,FormsModule,TranslatePipe,StoreCurrencyPipe,LocalDatePipe],templateUrl:'./carrier-portal.component.html',styleUrl:'./carrier-portal.component.css'})
export class CarrierPortalComponent{
 stateLabel=carrierStateLabel;actionLabel=carrierActionLabel;
 signedIn=false;username='';password='';error='';busy=false;jobs:any[]=[];page=1;pages=1;storeId='';area='';view='opportunities';updatedAt:Date|null=null;
 dashboard={available:0,applications:0,active:0,reported:0,completed:0,failed:0};stores:{id:string;name:string}[]=[];
 tabs=[{key:'opportunities',label:'Available shipments',icon:'↗'},{key:'applications',label:'My applications',icon:'◷'},{key:'active',label:'Active shipments',icon:'⇄'},{key:'completed',label:'Completed dispatches',icon:'✓'},{key:'all',label:'All activity',icon:'▦'}];
 metrics=[{key:'available' as const,label:'Available shipments',icon:'↗',view:'opportunities',note:'Ready orders waiting for a carrier'},{key:'applications' as const,label:'My applications',icon:'◷',view:'applications',note:'Waiting for merchant approval'},{key:'active' as const,label:'Active shipments',icon:'⇄',view:'active',note:'Assigned to your company'},{key:'completed' as const,label:'Completed dispatches',icon:'✓',view:'completed',note:'Closed by the merchant'}];
 private pending=new Map<string,{signature:string;command:any}>();
 constructor(private api:ApiService){try{const p=JSON.parse(atob((localStorage.getItem('shop_carrier_token')||'').split('.')[1].replace(/-/g,'+').replace(/_/g,'/')));this.signedIn=(p.role||p['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'])==='Carrier'&&p.exp*1000>Date.now();const saved=localStorage.getItem('shop_carrier_view');if(this.tabs.some(t=>t.key===saved))this.view=saved!;}catch{}if(this.signedIn)this.load();}
 login():void{this.busy=true;this.error='';this.api.post<any>('carrier/auth/login',{username:this.username,password:this.password}).subscribe({next:r=>{localStorage.setItem('shop_carrier_token',r.token);this.password='';this.signedIn=true;this.busy=false;this.load();},error:()=>{this.busy=false;this.error='Carrier sign in failed.';}});}
 logout():void{localStorage.removeItem('shop_carrier_token');localStorage.removeItem('shop_carrier_view');this.view='opportunities';this.signedIn=false;this.jobs=[];this.pending.clear();}
 get viewLabel():string{return this.tabs.find(t=>t.key===this.view)?.label||'All activity';}
 tabCount(key:string):number{return ({opportunities:this.dashboard.available,applications:this.dashboard.applications,active:this.dashboard.active,completed:this.dashboard.completed} as Record<string,number>)[key]??0;}
 selectView(view:string):void{if(this.busy)return;this.view=view;this.page=1;localStorage.setItem('shop_carrier_view',view);this.load();}
 filter():void{if(this.busy)return;this.page=1;this.load();}
 resetFilters():void{this.storeId='';this.area='';this.filter();}
 load():void{this.busy=true;this.api.get<any>('carrier/jobs',{page:this.page,storeId:this.storeId||null,view:this.view,area:this.area.trim()||null}).subscribe({next:r=>{this.jobs=r.items;this.dashboard=r.dashboard||this.dashboard;this.stores=r.storeOptions||[];this.page=r.page;this.pages=Math.max(1,Math.ceil(r.totalCount/r.pageSize));this.updatedAt=new Date();this.busy=false;},error:e=>{this.busy=false;if(e.status===401)this.logout();this.error='Could not load carrier jobs.';}});}
 act(j:any,action:string):void{
  if(this.busy)return;const fields={action,fee:action==='Apply'?Number(j.offerFee||0):0,notes:j.reportNotes||''};const signature=JSON.stringify(fields),key=j.storeId+':'+j.id;
  let p=this.pending.get(key);if(!p||p.signature!==signature){p={signature,command:{...fields,version:j.version,requestKey:crypto.randomUUID()}};this.pending.set(key,p);}
  this.busy=true;this.error='';this.api.post(`carrier/stores/${j.storeId}/jobs/${j.id}`,p.command).subscribe({next:()=>{this.pending.delete(key);this.busy=false;if(action==='Apply')this.view='applications';else if(action==='Accept')this.view='active';localStorage.setItem('shop_carrier_view',this.view);this.load();},error:e=>{this.busy=false;this.error=e?.error?.message||'Could not update carrier job.';if(e.status===400||e.status===409){this.pending.delete(key);this.load();}if(e.status===401)this.logout();}});
 }
}
