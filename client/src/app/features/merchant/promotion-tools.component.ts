import {Component,Input} from '@angular/core';
import {CommonModule} from '@angular/common';
import {FormsModule} from '@angular/forms';
import {TranslatePipe} from '../../core/i18n/translate.pipe';
import {ApiService} from '../../core/services/api.service';
interface Rule{id:number;version:number;automatic:boolean;minimumSubtotal:number;maximumDiscount:number|null;totalLimit:number|null;perCustomerLimit:number|null;}
interface Offer{id:string;title:string;body:string;titleAr:string;bodyAr:string;discountId:number;active:boolean;startsAt:string|null;endsAt:string|null;}
@Component({selector:'app-promotion-tools',standalone:true,imports:[CommonModule,FormsModule,TranslatePipe],templateUrl:'./promotion-tools.component.html',styleUrl:'./promotion-tools.component.css'})
export class PromotionToolsComponent{
 @Input() discounts:{id:number;code:string}[]=[];
 rules:{rule:Rule;usedCount:number}[]=[];offers:{version:number;offers:Offer[]}={version:0,offers:[]};analytics:any[]=[];rule:Rule=this.blank();busy=false;loading=true;error='';notice='';
 constructor(private api:ApiService){this.load();}
 blank():Rule{return{id:0,version:0,automatic:false,minimumSubtotal:0,maximumDiscount:null,totalLimit:null,perCustomerLimit:null};}
 load(){this.loading=true;this.api.get<any>('merchant/discounts/promotions').subscribe({next:d=>{this.rules=d.rules;this.offers=d.offers;this.analytics=d.analytics.offers;this.loading=false;},error:e=>{this.loading=false;this.error=e?.error?.message||'Could not load promotion settings.';}});}
 choose(id:number){this.rule={...(this.rules.find(r=>r.rule.id===+id)?.rule||{...this.blank(),id:+id})};}
 saveRule(){if(this.busy||!this.rule.id)return;this.busy=true;this.error='';this.api.put<Rule>('merchant/discounts/promotions/rules',this.rule).subscribe({next:r=>{this.rule=r;this.busy=false;this.notice='Promotion limits saved.';this.api.get<any>('merchant/discounts/promotions').subscribe({next:d=>{this.rules=d.rules;this.analytics=d.analytics.offers;},error:()=>{}});},error:e=>{this.busy=false;this.error=e?.error?.message||'Could not save promotion settings.';}});}
 addOffer(){if(this.offers.offers.length>=10)return;this.offers.offers.push({id:crypto.randomUUID().replace(/-/g,''),title:'',body:'',titleAr:'',bodyAr:'',discountId:this.discounts[0]?.id||0,active:false,startsAt:null,endsAt:null});}
 saveOffers(){if(this.busy)return;this.busy=true;this.error='';const payload={...this.offers,offers:this.offers.offers.map(o=>({...o,startsAt:o.startsAt?new Date(o.startsAt).toISOString():null,endsAt:o.endsAt?new Date(o.endsAt).toISOString():null}))};this.api.put<typeof this.offers>('merchant/discounts/promotions/offers',payload).subscribe({next:r=>{this.offers=r;this.busy=false;this.notice='Store offers saved.';this.load();},error:e=>{this.busy=false;this.error=e?.error?.message||'Could not save promotion settings.';}});}
 local(value:string|null){if(!value)return '';const d=new Date(value);return new Date(d.getTime()-d.getTimezoneOffset()*60000).toISOString().slice(0,16);}
}
