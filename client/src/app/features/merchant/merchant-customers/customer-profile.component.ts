import {Component,OnInit,OnDestroy} from '@angular/core';
import {CommonModule} from '@angular/common';
import {FormsModule} from '@angular/forms';
import {ActivatedRoute,Router,RouterLink} from '@angular/router';
import {combineLatest,Subscription} from 'rxjs';
import {ApiService} from '../../../core/services/api.service';
import {TranslatePipe} from '../../../core/i18n/translate.pipe';
import {LocalDatePipe} from '../../../core/i18n/format.pipe';
import {StoreCurrencyPipe} from '../../../core/pipes/store-currency.pipe';
interface CustomerProfile {customer:{id:number;fullName:string;email:string;phone:string|null;marketingConsent:boolean;isRegistered:boolean;createdAt:string};purchases:{orderCount:number;lastOrderAt:string|null;currencies:{currencyCode:string;deliveredOrders:number;deliveredTotal:number}[]}|null;canViewOrders:boolean;canViewReturns:boolean;canManageNotes:boolean;}
interface CustomerOrder{id:number;orderNumber:string;status:string;behavior:string;total:number;currencyCode:string;paymentMethod:string;paymentStatus:string;placedAt:string;}
interface CustomerReturn{id:string;orderId:number;orderNumber:string;productName:string;quantity:number;state:string;restocked:boolean;refundAmount:number;currencyCode:string;createdAtUtc:string;}
interface CustomerNote{id:string;text:string;actorName:string;createdAtUtc:string;}
interface Page<T>{items:T[];totalCount:number;page:number;pageSize:number;}
@Component({standalone:true,imports:[CommonModule,FormsModule,RouterLink,TranslatePipe,LocalDatePipe,StoreCurrencyPipe],templateUrl:'./customer-profile.component.html',styleUrl:'./customer-profile.component.css'})
export class CustomerProfileComponent implements OnInit,OnDestroy{
  profile:CustomerProfile|null=null;id=0;loading=false;error='';sectionError='';sectionLoading=false;saving=false;noteError='';notice='';draft='';
  tab='notes';page=1;pageSize=20;totalCount=0;orders:CustomerOrder[]=[];returns:CustomerReturn[]=[];notes:CustomerNote[]=[];
  private requestedTab='';private key='';private sentText='';private routeRequest?:Subscription;private profileRequest?:Subscription;private sectionRequest?:Subscription;private noteRequest?:Subscription;
  constructor(private api:ApiService,private route:ActivatedRoute,private router:Router){}
  get pages():number{return Math.max(1,Math.ceil(this.totalCount/this.pageSize));}
  ngOnInit():void{this.routeRequest=combineLatest([this.route.paramMap,this.route.queryParamMap]).subscribe(([p,q])=>{
    const id=Number(p.get('id'));if(id!==this.id){this.draft='';this.key='';this.noteRequest?.unsubscribe();this.saving=false;this.notice='';this.noteError='';}
    this.id=Number.isSafeInteger(id)&&id>0?id:0;const page=Number(q.get('page')),size=Number(q.get('pageSize'));
    this.page=Number.isSafeInteger(page)&&page>0?page:1;this.pageSize=[20,50,100].includes(size)?size:20;this.requestedTab=q.get('tab')||'';this.load();
  });}
  ngOnDestroy():void{this.routeRequest?.unsubscribe();this.profileRequest?.unsubscribe();this.sectionRequest?.unsubscribe();this.noteRequest?.unsubscribe();}
  load():void{
    this.profileRequest?.unsubscribe();this.sectionRequest?.unsubscribe();this.profile=null;this.orders=[];this.returns=[];this.notes=[];this.totalCount=0;this.error='';this.sectionError='';this.loading=false;this.sectionLoading=false;
    if(!this.id){this.error='Customer not found.';return;}this.loading=true;
    this.profileRequest=this.api.get<CustomerProfile>('merchant/customers/'+this.id).subscribe({next:p=>{this.profile=p;this.loading=false;const allowed=['notes',...(p.canViewOrders?['orders']:[]),...(p.canViewReturns?['returns']:[])];this.tab=allowed.includes(this.requestedTab)?this.requestedTab:p.canViewOrders?'orders':'notes';this.loadSection();},error:e=>{this.loading=false;this.error=e?.status===404?'Customer not found.':'Could not load customer profile.';}});
  }
  select(tab:string):void{if(!this.saving)this.router.navigate([],{relativeTo:this.route,queryParamsHandling:'merge',queryParams:{tab,page:1}});}
  go(page:number,size=this.pageSize):void{if(!this.sectionLoading&&!this.saving&&page>0)this.router.navigate([],{relativeTo:this.route,queryParamsHandling:'merge',queryParams:{tab:this.tab,page,pageSize:size}});}
  private fetch<T>(kind:string,set:(items:T[])=>void):void{
    this.sectionRequest=this.api.get<Page<T>>('merchant/customers/'+this.id+'/'+kind,{page:this.page,pageSize:this.pageSize}).subscribe({next:r=>{set(r.items);this.totalCount=r.totalCount;this.sectionLoading=false;if(this.page>this.pages)this.go(this.pages);},error:()=>{this.sectionLoading=false;this.sectionError='Could not load this customer section.';}});
  }
  loadSection():void{
    this.sectionRequest?.unsubscribe();this.orders=[];this.returns=[];this.notes=[];this.totalCount=0;this.sectionError='';this.sectionLoading=true;
    if(this.tab==='orders')this.fetch<CustomerOrder>('orders',rows=>this.orders=rows);
    else if(this.tab==='returns')this.fetch<CustomerReturn>('returns',rows=>this.returns=rows);
    else this.fetch<CustomerNote>('notes',rows=>this.notes=rows);
  }
  addNote():void{
    const text=this.draft.trim();if(this.saving||!this.profile?.canManageNotes||!text||text.length>2000)return;
    if(!this.key||this.sentText!==text){this.key=crypto.randomUUID();this.sentText=text;}this.saving=true;this.noteError='';this.notice='';
    this.noteRequest=this.api.post<CustomerNote>('merchant/customers/'+this.id+'/notes',{requestKey:this.key,text}).subscribe({next:()=>{this.saving=false;this.draft='';this.key='';this.notice='Internal note added.';if(this.page!==1)this.go(1);else this.loadSection();},error:e=>{this.saving=false;this.noteError=e?.error?.message||'The note could not be confirmed. Retry with the same text and request key.';}});
  }
}
