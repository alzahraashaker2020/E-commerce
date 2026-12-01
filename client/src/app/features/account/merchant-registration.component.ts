import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PlatformPublicService } from '../platform/platform-public.service';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { RuntimeService } from '../../core/services/runtime.service';
import { ApiService } from '../../core/services/api.service';
interface TrialPlan {nameAr:string;descriptionAr:string;priceMinor:number;currency:string;periodMonths:number;description:string;featuresJson:string;version:number;id:number;name:string;trialDays:number;maxProducts:number|null;}
interface ApplicationStatus {id:string;state:string;storeName:string;username:string;reviewNote:string;host:string|null;}
@Component({standalone:true,imports:[CommonModule,FormsModule,RouterLink,TranslatePipe],templateUrl:'./merchant-registration.component.html',styleUrl:'./merchant-registration.component.css'})
export class MerchantRegistrationComponent {
 readonly runtime=inject(RuntimeService);readonly publicSite=inject(PlatformPublicService);private route=inject(ActivatedRoute);private api=inject(ApiService);
 plans:TrialPlan[]=[];loading=false;busy=false;plansError='';error='';sent=false;confirm='';statusEmail='';statusPassword='';status:ApplicationStatus|null=null;
 draft={fullName:'',email:'',phone:'',username:'',password:'',storeName:'',businessCategory:'',businessDescription:'',businessMode:'Commerce',planId:0,acceptTerms:false};
 constructor(){if(this.runtime.saasEnabled)this.loadPlans();}
 loadPlans():void{if(this.loading)return;this.loading=true;this.plansError='';this.api.get<TrialPlan[]>('platform/onboarding/plans').subscribe({next:p=>{this.plans=p;const selected=this.draft.planId||Number(this.route.snapshot.queryParamMap.get('planId'));this.draft.planId=p.some(plan=>plan.id===selected)?selected:0;this.loading=false;},error:()=>{this.loading=false;this.plansError='Unable to load available trial plans.';}});}

 planSummary(p:TrialPlan):string {if(p.priceMinor===0&&p.trialDays>0)return p.trialDays+' '+this.publicSite.language.text('days');return new Intl.NumberFormat(this.publicSite.language.locale,{style:'currency',currency:p.currency}).format(p.priceMinor/100)+' / '+p.periodMonths+' '+this.publicSite.language.text('month(s)');}
 get selectedPlan():TrialPlan|undefined{return this.plans.find(p=>p.id===this.draft.planId);}
 submit():void{if(this.busy||!this.draft.acceptTerms||!this.draft.planId||this.draft.password!==this.confirm)return;
 this.busy=true;this.error='';this.api.post('platform/onboarding/applications',{...this.draft,planVersion:this.plans.find(p=>p.id===this.draft.planId)?.version}).subscribe({next:()=>{this.busy=false;this.sent=true;this.statusEmail=this.draft.email;this.draft.password='';this.confirm='';},error:e=>{this.busy=false;this.error=e.error?.message??'Unable to submit application.';}});}
 checkStatus():void{if(this.busy)return;this.busy=true;this.error='';this.status=null;
 this.api.post<ApplicationStatus>('platform/onboarding/status',{email:this.statusEmail,password:this.statusPassword}).subscribe({next:s=>{this.busy=false;this.status=s;this.statusPassword='';},error:e=>{this.busy=false;this.error=e.error?.message??'Unable to check application status.';}});}
 storeLogin():string{return this.status?.host ? location.protocol+'//'+this.status.host+(location.port?':'+location.port:'')+'/merchant/login' : '/merchant/login';}
}
