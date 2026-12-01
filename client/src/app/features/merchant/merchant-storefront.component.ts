import {StorefrontStarterComponent} from './storefront-starter.component';
import {applyStoreStarter} from './storefront-starter';
import { LocalDatePipe } from '../../core/i18n/format.pipe';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { Component,OnInit,OnDestroy } from '@angular/core';
import {ActivatedRoute,Router,RouterLink} from '@angular/router';
import {Subscription} from 'rxjs';
import {MerchantAccessService} from '../../core/services/merchant-access.service';
import {ThemeChoice,THEMES,themeVariables} from '../../core/services/storefront-theme';
import { CommonModule } from '@angular/common';
import {StorefrontFieldGuideDirective} from './storefront-field-guide.directive';
import { FormsModule,NgForm } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { ApiService } from '../../core/services/api.service';
import { RuntimeService } from '../../core/services/runtime.service';
import { StorefrontService } from '../../core/services/storefront.service';
import { ImageUrlPipe } from '../../core/pipes/image-url.pipe';
import { environment } from '../../../environments/environment';
@Component({standalone:true,imports:[StorefrontStarterComponent,StorefrontFieldGuideDirective,RouterLink,LocalDatePipe,TranslatePipe,CommonModule,FormsModule,ImageUrlPipe],templateUrl:'./merchant-storefront.component.html',styleUrl:'./merchant-storefront.component.css'})
export class MerchantStorefrontComponent implements OnInit,OnDestroy{
 starterOpen=false;private starterBackup:any=null;
 get canUndoStarter():boolean{return !!this.starterBackup;}
 applyStarter(event:{draft:any;replace:boolean}):void{this.starterBackup=JSON.parse(JSON.stringify(this.content));this.content=applyStoreStarter(this.content,event.draft,event.replace);this.starterOpen=false;this.saved=false;this.issues=[];this.select('themes');}
 undoStarter():void{if(!this.starterBackup||this.saving||this.uploading)return;this.content=this.starterBackup;this.starterBackup=null;this.saved=false;this.issues=[];}
 readonly blocks=[{key:'categories',title:'Collection photo cards'},{key:'banner0',title:'Main campaign banner'},{key:'ages',title:'Shop by age cards'},...Array.from({length:6},(_,i)=>({key:'section'+i,title:'Product selection'})),{key:'banner1',title:'Second campaign banner'},{key:'benefits',title:'Service highlights'}];
 issues:{label:string;tab:string;name:string;message:string}[]=[];
 ensureLayout(theme=this.content.theme):void{
 const order=theme==='atelier'?['banner0','section0','categories','banner1','benefits','ages']:theme==='boutique'?['banner0','categories','section0','banner1','ages','benefits']:theme==='classic'?['banner0','categories','section0','ages','banner1','benefits']:['categories','banner0','ages','section0','banner1','benefits'];const previous=this.content.homeLayout||[];
 const keys=order.flatMap(key=>key==='section0'?Array.from({length:Math.max(1,this.content.sections.length)},(_,i)=>'section'+i):[key]);
 this.content.homeLayout=keys.map(key=>({key,visible:previous.find((b:any)=>b.key===key)?.visible??true}));
 }
 get layout():any[]{return this.content?.homeLayout||[];}
 blockTitle(key:string):string{const i=Number(key.replace('section',''));return key.startsWith('section')&&this.content.sections[i]?.title?this.content.sections[i].title:this.blocks.find(b=>b.key===key)?.title||key;}
 blockReady(key:string):boolean{if(key.startsWith('banner'))return !!this.content.banners[Number(key.slice(6))];if(key.startsWith('section'))return !!this.content.sections[Number(key.slice(7))];return !!this.content[key]?.length;}
 editBlock(key:string):void{const group=key.startsWith('banner')?'banners':key.startsWith('section')?'sections':key;this.router.navigate([],{relativeTo:this.route,queryParamsHandling:'merge',queryParams:{tab:'content'}}).then(()=>setTimeout(()=>{const element=document.getElementById('content-group-'+group);if(element instanceof HTMLDetailsElement)element.open=true;element?.scrollIntoView({block:'start',behavior:'smooth'});}));}
 issueInfo(name:string):{label:string;tab:string}{
 if(name.startsWith('home'))return {label:this.brandFields.find(f=>f.key===name.slice(4))?.label||'Home page copy',tab:'content'};const brand=this.brandFields.find(f=>f.key===name);if(brand)return {label:brand.label,tab:'settings'};
 for(const group of this.groups)for(let i=0;i<(this.content[group.key]||[]).length;i++)for(const f of group.fields)if(name===group.key+i+f.key)return {label:group.title+' · '+(i+1)+' · '+f.label,tab:'content'};
 if(name.startsWith('page'))return {label:'Store pages & policies',tab:'content'};
 return {label:({whatsapp:'WhatsApp international number',instagram:'Instagram link',facebook:'Facebook link',supportAddress:'Store address',seoTitle:'Browser title',seoDescription:'Search description'} as Record<string,string>)[name]||'Store settings',tab:'settings'};
 }
 validate(form?:NgForm):boolean{
 this.issues=[];if(form)for(const [name,control]of Object.entries(form.controls))if(control.invalid){control.markAsTouched();this.issues.push({...this.issueInfo(name),name,message:control.errors?.['required']?'This field is required.':'Check this field before saving.'});}
 for(const key of ['categories','ages','banners'])for(const [i,row]of this.content[key].entries())if(!row.imageUrl&&!row.usePlaceholder)this.issues.push({label:this.groups.find(g=>g.key===key).title+' · '+(i+1),name:key+i+'imageUrl',tab:'content',message:'Upload an image or remove this unused item.'});if(!this.content.brandName?.trim()&&!this.issues.some(i=>i.name==='brandName'))this.issues.push({label:'Brand name',tab:'settings',name:'brandName',message:'This field is required.'});
 for(const group of this.groups)for(const [i,row] of this.content[group.key].entries())for(const f of group.fields)if(f.required&&!String(row[f.key]??'').trim()&&!this.issues.some(issue=>issue.name===group.key+i+f.key))this.issues.push({label:group.title+' · '+(i+1)+' · '+f.label,name:group.key+i+f.key,tab:'content',message:'This field is required.'});
 return this.issues.length===0;
 }
 focusIssue(issue:{tab:string;name:string}):void{this.router.navigate([],{relativeTo:this.route,queryParamsHandling:'merge',queryParams:{tab:issue.tab}}).then(()=>setTimeout(()=>{const element=document.getElementsByName(issue.name)[0];if(element){let parent=element.parentElement;while(parent){if(parent instanceof HTMLDetailsElement)parent.open=true;parent=parent.parentElement;}}element?.scrollIntoView({block:'center',behavior:'smooth'});element?.focus();}));}
 homeField=(field:any)=>!['supportEmail','supportPhone'].includes(field.key);
 tab='settings';private tabRequest?:Subscription;readonly themes=THEMES;readonly pageKinds=[{slug:'about',title:'About us'},{slug:'shipping',title:'Shipping policy'},{slug:'returns',title:'Returns policy'},{slug:'privacy',title:'Privacy policy'},{slug:'terms',title:'Terms of service'}];
 get previewStyle():Record<string,string>{return this.content?themeVariables(this.content):{};}
 ngOnInit():void{this.tabRequest=this.route.queryParamMap.subscribe(q=>this.tab=['settings','content','themes'].includes(q.get('tab')||'')?q.get('tab')!:'settings');}
 ngOnDestroy():void{this.tabRequest?.unsubscribe();}
 select(tab:string):void{this.router.navigate([],{relativeTo:this.route,queryParamsHandling:'merge',queryParams:{tab}});}
 chooseTheme(theme:ThemeChoice):void{this.content.theme=theme.key;if(theme.key==='atelier')this.content.cornerStyle='square';this.content.useCustomColors=false;this.content.primaryColor=theme.primary;this.ensureLayout(theme.key);this.saved=false;}
 palette(primary:string,accent:string,background:string,text:string):void{Object.assign(this.content,{primaryColor:primary,accentColor:accent,backgroundColor:background,textColor:text,useCustomColors:true});this.saved=false;}
 addPage():void{const kind=this.pageKinds.find(k=>!this.content.pages.some((p:any)=>p.slug===k.slug));if(kind)this.content.pages.push({...kind,body:'',isPublished:false});}
 get themeLabel():string{return this.themes.find(t=>t.key===this.content?.theme)?.name||'Classic home store';}
 defaults(c:any):any{return {pageLinksPlacement:'footer',homeLayout:[],navigation:[],promotions:[],categories:[],ages:[],banners:[],sections:[],benefits:[],merchandising:[],logoUrl:'',useCustomColors:false,accentColor:'#b5745f',backgroundColor:'#faf6f3',textColor:'#3a2c26',cornerStyle:'soft',supportAddress:'',instagramUrl:'',facebookUrl:'',whatsAppNumber:'',seoTitle:'',seoDescription:'',pages:[],...c};}
 content:any;categories:any[]=[];products:any[]=[];subscribers:any[]=[];error='';saved=false;saving=false;uploading=false;
 brandFields:any[]=[{key:'brandName',label:'Brand name',max:80,required:true},{key:'brandSubtitle',label:'Brand subtitle',max:100},{key:'announcement',label:'Announcement'},{key:'shippingText',label:'Delivery message',max:160},{key:'introEyebrow',label:'Intro label',max:120},{key:'introTitle',label:'Home page heading'},{key:'agesTitle',label:'Age section heading'},{key:'footerText',label:'Footer note',max:200},{key:'supportEmail',label:'Support email',type:'email',max:160},{key:'supportPhone',label:'Support phone',max:60},{key:'newsletterTitle',label:'Newsletter heading',max:120},{key:'newsletterSubtitle',label:'Newsletter description'}];
 groups:any[]=[
 {key:'promotions',title:'Top promotion strip',item:'promotion',max:4,fields:[{key:'label',label:'Title',max:80,required:true},{key:'subtitle',label:'Subtitle',max:120},{key:'categoryId',label:'Collection',type:'category'}]},
 {key:'navigation',title:'Navigation links',item:'link',max:10,fields:[{key:'label',label:'Menu text',max:80,required:true},{key:'categoryId',label:'Collection',type:'category'}]},
 ...[{key:'categories',title:'Collection photo cards',max:12},{key:'ages',title:'Shop by age cards',max:8}].map(g=>({...g,item:'photo card',fields:[{key:'label',label:'Title',max:80,required:true},{key:'categoryId',label:'Collection',type:'category'},{key:'imageUrl',label:'Photo',type:'image'}]})),
 {key:'banners',title:'Campaign banners',item:'banner',max:2,fields:[{key:'eyebrow',label:'Label',max:60},{key:'title',label:'Title',max:120,required:true},{key:'subtitle',label:'Subtitle'},{key:'buttonLabel',label:'Button text',max:60},{key:'categoryId',label:'Collection',type:'category'},{key:'imageUrl',label:'Banner image',type:'image'},{key:'backgroundColor',label:'Background color',type:'color'},{key:'textColor',label:'Text color',type:'color'}]},
 {key:'sections',title:'Featured product selections',item:'selection',max:6,fields:[{key:'title',label:'Heading',max:120,required:true},{key:'eyebrow',label:'Label',max:60},{key:'subtitle',label:'Description'},{key:'categoryId',label:'Shop collection link',type:'category'}]},
 {key:'merchandising',title:'Product labels and compare-at prices',item:'product label',max:100,fields:[{key:'productId',label:'Product',type:'product'},{key:'compareAtPrice',label:'Compare-at price (actual sale price stays under Products)',type:'number'},{key:'badge',label:'Label, e.g. New',max:40}]},
 {key:'benefits',title:'Service highlights',item:'highlight',max:6,fields:[{key:'title',label:'Title',max:100,required:true},{key:'subtitle',label:'Description',max:160}]}];
 constructor(private api:ApiService,private http:HttpClient,private storefront:StorefrontService,public runtime:RuntimeService,private route:ActivatedRoute,private router:Router,public access:MerchantAccessService){this.load();}
 load():void{this.content=undefined;this.starterBackup=null;this.error='';this.saved=false;this.api.get('merchant/storefront').subscribe({next:c=>this.content=this.defaults(c),error:()=>this.error='Could not load storefront settings.'});this.api.get<{categories:any[];products:any[]}>('merchant/storefront/editor-options').subscribe({next:r=>{this.categories=r.categories;this.products=r.products;},error:()=>this.error='Could not load storefront collections and products.'});}
 reload(message:string):void{if(this.saving||this.uploading)return;if(this.content&&!window.confirm(message))return;this.load();}
 add(group:any):void{const row:any={};for(const f of group.fields)row[f.key]=f.type==='category'?null:f.type==='product'?this.products[0]?.id:f.type==='number'?null:f.type==='color'?(f.key==='textColor'?'#203047':'#e8edf2'):'';if(group.key==='sections')row.productIds=[];if(group.key==='merchandising')row.collectionIds=[];this.content[group.key].push(row);if(group.key==='sections'&&this.layout.length){const key='section'+(this.content.sections.length-1);if(!this.layout.some(b=>b.key===key))this.layout.push({key,visible:true});}}
 removeRow(group:any,index:number):void{
 this.content[group.key].splice(index,1);
 const prefix=group.key==='sections'?'section':group.key==='banners'?'banner':null;
 if(prefix&&this.layout.length)this.content.homeLayout=this.layout.filter(b=>b.key!==prefix+index).map(b=>b.key.startsWith(prefix)&&+b.key.slice(prefix.length)>index?{...b,key:prefix+(+b.key.slice(prefix.length)-1)}:b);
 }
 move(list:any[],i:number,d:number):void{const next=i+d;if(next>=0&&next<list.length){const row=list.splice(i,1)[0];list.splice(next,0,row);const prefix=list===this.content.sections?'section':list===this.content.banners?'banner':null;if(prefix&&this.layout.length)this.content.homeLayout=this.layout.map(b=>b.key===prefix+i?{...b,key:prefix+next}:b.key===prefix+next?{...b,key:prefix+i}:b);this.saved=false;}}
 toggleCollection(row:any,id:number):void{row.collectionIds=row.collectionIds||[];row.collectionIds=row.collectionIds.includes(id)?row.collectionIds.filter((n:number)=>n!==id):[...row.collectionIds,id];}
 toggle(s:any,id:number):void{if(s.productIds.includes(id))s.productIds=s.productIds.filter((p:number)=>p!==id);else if(s.productIds.length<16)s.productIds.push(id);}
 upload(event:Event,target:any,key='imageUrl'):void{if(this.uploading||this.saving)return;const input=event.target as HTMLInputElement;const file=input.files?.[0];if(!file)return;this.uploading=true;this.error='';const data=new FormData();data.append('file',file);this.http.post<any>(environment.apiBaseUrl+'/merchant/uploads',data).subscribe({next:r=>{target[key]=typeof r.data==='string'?r.data:r.data.url;if(key==='imageUrl')target.usePlaceholder=false;this.uploading=false;input.value='';},error:e=>{this.uploading=false;input.value='';this.error=e.error?.message||'Could not upload photo.';}});}
 save(form?:NgForm):void{if(!this.content||this.saving||this.uploading)return;if(!this.validate(form))return;this.saving=true;this.error='';this.saved=false;this.api.put('merchant/storefront',this.content).subscribe({next:c=>{this.content=this.defaults(c);this.starterBackup=null;this.saving=false;this.saved=true;this.storefront.reload();this.runtime.refreshStore().catch(()=>{});},error:e=>{this.saving=false;this.error=e.error?.message||'Unable to save storefront.';}});}
 loadSubscribers():void{this.api.get<any[]>('merchant/storefront/subscribers').subscribe({next:s=>this.subscribers=s,error:()=>this.error='Unable to load signups.'});}
}
