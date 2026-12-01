import {Component,OnInit,OnDestroy} from '@angular/core';
import {CommonModule} from '@angular/common';
import {ActivatedRoute,RouterLink} from '@angular/router';
import {Subscription} from 'rxjs';
import {ApiService} from '../../core/services/api.service';
import {TranslatePipe} from '../../core/i18n/translate.pipe';
@Component({standalone:true,imports:[CommonModule,RouterLink,TranslatePipe],template:`<article class="store-page"><a routerLink="/">← {{'Back to store'|t}}</a><p *ngIf="loading" role="status">{{'Loading…'|t}}</p><p *ngIf="error" role="alert">{{error|t}}</p><ng-container *ngIf="page"><h1>{{page.title|t}}</h1><div class="page-copy" dir="auto">{{page.body|t}}</div></ng-container></article>`,styles:[`.store-page{max-width:850px;margin:35px auto 70px;padding:20px}.store-page h1{font-size:clamp(28px,4vw,44px);margin-block:30px}.page-copy{white-space:pre-wrap;overflow-wrap:anywhere;line-height:2;font-size:16px}[role=alert]{color:#a33}`]})
export class StorePageComponent implements OnInit,OnDestroy{
 page:{slug:string;title:string;body:string}|null=null;loading=false;error='';private routeRequest?:Subscription;private request?:Subscription;
 constructor(private api:ApiService,private route:ActivatedRoute){}
 ngOnInit():void{this.routeRequest=this.route.paramMap.subscribe(p=>{this.request?.unsubscribe();this.page=null;this.error='';this.loading=true;this.request=this.api.get<{slug:string;title:string;body:string}>('storefront/pages/'+encodeURIComponent(p.get('slug')||'')).subscribe({next:r=>{this.page=r;this.loading=false;},error:e=>{this.loading=false;this.error=e?.status===404?'This store page is not available.':'Could not load the store page.';}});});}
 ngOnDestroy():void{this.routeRequest?.unsubscribe();this.request?.unsubscribe();}
}
