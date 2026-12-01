import { Injectable } from '@angular/core';
import {Title,Meta} from '@angular/platform-browser';
import {themeVariables} from './storefront-theme';
import { LanguageService } from '../i18n/language.service';
import { RuntimeService } from './runtime.service';
import { ApiService } from './api.service';
import { ProductDetail } from '../models/api.models';
export interface StorefrontLink{usePlaceholder?:boolean;label:string;subtitle?:string;categoryId:number|null;imageUrl?:string;}
export interface StorefrontDocument{pageLinksPlacement?:'header'|'footer'|'both';homeLayout?:{key:string;visible:boolean}[];logoUrl?:string;useCustomColors?:boolean;accentColor?:string;backgroundColor?:string;textColor?:string;cornerStyle?:string;supportAddress?:string;instagramUrl?:string;facebookUrl?:string;whatsAppNumber?:string;seoTitle?:string;seoDescription?:string;pages?:{slug:string;title:string;body:string;isPublished:boolean}[];includeInMarketplace:boolean;version:number;businessMode:string;translations:Record<string,string>;theme:string;brandName:string;brandSubtitle:string;announcement:string;shippingText:string;primaryColor:string;introEyebrow:string;introTitle:string;agesTitle:string;footerText:string;supportEmail:string;supportPhone:string;newsletterEnabled:boolean;newsletterTitle:string;newsletterSubtitle:string;navigation:StorefrontLink[];promotions:StorefrontLink[];categories:StorefrontLink[];ages:StorefrontLink[];banners:any[];sections:any[];benefits:any[];merchandising:any[];}
@Injectable({providedIn:'root'})
export class StorefrontService{
  content:StorefrontDocument|null=null;loaded=false;products:ProductDetail[]=[];error='';
  constructor(private api:ApiService,runtime:RuntimeService,private language:LanguageService,private title:Title,private meta:Meta){if(!runtime.isPlatformHost&&(!location.pathname.startsWith('/platform')||!runtime.saasEnabled))this.reload();else this.loaded=true;}
  get kids():boolean{return this.content?.theme==='kids';}
 get managed():boolean{return this.content?.theme==='kids'||this.content?.theme==='boutique'||this.content?.theme==='atelier'||!!this.content?.homeLayout?.length;}
 get homeBlocks():{key:string;visible:boolean}[]{const c=this.content;if(!c)return [];if(c.homeLayout?.length)return c.homeLayout;const keys=['categories','banner0','ages'];c.sections.forEach((_,i)=>{keys.push('section'+i);if(i===0)keys.push('banner1');});keys.push('benefits');return keys.map(key=>({key,visible:true}));}
 get themeStyles():Record<string,string>{return this.content?themeVariables(this.content):{};}
 get primary():string{return this.themeStyles['--store-primary']||'#426fb0';}
 get headerPages(){return this.content?.pageLinksPlacement==='header'||this.content?.pageLinksPlacement==='both'?this.pages:[];}
 get footerPages(){return this.content?.pageLinksPlacement==='header'?[]:this.pages;}
 get pages(){return (this.content?.pages||[]).filter(p=>p.isPublished);}
  reload():void{this.api.get<StorefrontDocument>('storefront').subscribe({next:c=>{this.content=c;this.products=[];this.error='';if(!/^\/(merchant|admin|platform|carrier)(?:[/?#]|$)/.test(location.pathname)){this.title.setTitle(c.seoTitle||c.brandName);if(c.seoDescription)this.meta.updateTag({name:'description',content:c.seoDescription});else this.meta.removeTag('name=description');}this.language.translations=c.translations||{};this.loaded=true;const ids=[...new Set(c.sections.flatMap((s:any)=>s.productIds as number[]))];if(ids.length)this.api.get<any>('storefront/products',{ids:ids.join(','),pageSize:100}).subscribe({next:r=>this.products=r.items,error:()=>this.error='Could not load the collection. Please refresh.'});},error:()=>{this.loaded=true;this.error='Storefront content is temporarily unavailable.';}});}
  metadata(id:number):any{return this.content?.merchandising.find(m=>m.productId===id)||{};}
  sectionProducts(section:any):ProductDetail[]{return section.productIds.map((id:number)=>this.products.find(p=>p.id===id)).filter(Boolean);}
}
