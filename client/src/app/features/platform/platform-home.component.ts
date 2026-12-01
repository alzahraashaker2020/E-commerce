import { PlatformOverviewComponent } from './platform-overview.component';
import { Component,inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { LanguageSwitchComponent } from '../../core/i18n/language-switch.component';
import { ApiService } from '../../core/services/api.service';
import { PlatformPublicService } from './platform-public.service';
@Component({selector:'app-platform-home',standalone:true,imports:[CommonModule,RouterLink,TranslatePipe,LanguageSwitchComponent,PlatformOverviewComponent],templateUrl:'./platform-home.component.html',styleUrl:'./platform-home.component.css'})
export class PlatformHomeComponent {
 readonly site=inject(PlatformPublicService);private api=inject(ApiService);plans:any[]=[];products:any[]=[];error='';menuOpen=false;loadingPlans=false;
 readonly features=[
  {icon:'M3 10h18M5 10v10h14V10M3 10l2-7h14l2 7M9 20v-6h6v6',title:'A storefront with your signature.',description:'Choose your colours, arrange your collections and present your products in Arabic and English.'},
  {icon:'M3 7l9-4 9 4v10l-9 4-9-4V7zm0 0l9 4 9-4M12 11v10M7 5l10 4',title:'Every option. The right stock.',description:'Manage product photos, sizes, colours and available quantities without losing the details.'},
  {icon:'M6 3h12v18l-3-2-3 2-3-2-3 2V3zm3 5h6m-6 4h6m-6 4h3',title:'Orders with a clearer story.',description:'Review items, customer details and status history, then print a preparation summary.'},
  {icon:'M3 6h11v11H3V6zm11 4h4l3 4v3h-7M7 19a2 2 0 1 0 0-4 2 2 0 0 0 0 4zm10 0a2 2 0 1 0 0-4 2 2 0 0 0 0 4z',title:'Keep delivery in the picture.',description:'Record shipping, tracking and cash collections alongside the orders they belong to.'},
  {icon:'M10 18a8 8 0 1 0 0-16 8 8 0 0 0 0 16zm6-2l6 6M7 10h6m-3-3v6',title:'Another way to be discovered.',description:'Publish eligible products to the shared marketplace and bring shoppers to your store.'},
  {icon:'M8 3h8v18H8V3zm3 15h2M3 8H1v8h2m18-8h2v8h-2',title:'Thoughtful on every screen.',description:'Give customers a consistent shopping journey on a phone, tablet or desktop.'}
 ];
 readonly faqs=[
  {question:'Do I need technical experience?',answer:'You manage products, store content and orders from your merchant workspace. You do not need to edit code to run your store.'},
  {question:'When can I access my merchant workspace?',answer:'Choose a published plan and submit your business details. Platform administrators review your application before activating the store.'},
  {question:'Can I change my store colours and content?',answer:'Yes. Use the store settings and design tools to manage your identity, collections and supported homepage sections. Available tools depend on your plan.'},
  {question:'Are online payments available now?',answer:'Cash on delivery is supported. Card payments remain unavailable until a payment provider is connected. Paid subscriptions currently require manual verification.'},
  {question:'Will my products appear beside other merchants?',answer:'Your store has its own products and orders. Public marketplace visibility depends on your plan and publishing settings; private customer and order data is not displayed there.'},
  {question:'Can customers shop in Arabic and English?',answer:'Yes. The interface supports both languages. You can also manage translations for your store content from your merchant workspace.'}
 ];
 constructor(){this.loadPlans();this.api.get<any>('platform/marketplace',{pageSize:4}).subscribe({next:r=>this.products=r.items,error:()=>{}});}
 loadPlans():void{if(this.loadingPlans)return;this.loadingPlans=true;this.error='';this.api.get<any[]>('platform/onboarding/plans').subscribe({next:p=>{this.plans=p;this.loadingPlans=false;},error:()=>{this.error='Unable to load subscription plans.';this.loadingPlans=false;}});}
}
