import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiService } from '../../core/services/api.service';
import { MerchantAccessService } from '../../core/services/merchant-access.service';
import { MerchantAuthService } from '../../core/services/merchant-auth.service';
import { PERMISSION_LABELS } from './merchant-staff.component';
@Component({ standalone:true, imports:[CommonModule,FormsModule,TranslatePipe], template:`
<h1>{{ 'My access' | t }}</h1><section class="card"><h2>{{ access.session?.username }}</h2><p>{{ (access.owner ? 'Owner' : access.session?.roleName || '') | t }}</p><p *ngIf="access.owner">{{ 'Owner accounts retain full store access.' | t }}</p><ul *ngIf="!access.owner"><li *ngFor="let permission of access.session?.permissions">{{ labels[permission] | t }}</li></ul></section>
<form class="card" *ngIf="!access.owner" #passwordForm="ngForm" (ngSubmit)="changePassword()"><h2>{{ 'Change password' | t }}</h2><p class="alert alert-error" *ngIf="error" role="alert">{{ error | t }}</p><label>{{ 'Current password' | t }}<input type="password" name="current" [(ngModel)]="currentPassword" required maxlength="128" autocomplete="current-password"></label><label>{{ 'New password' | t }}<input type="password" name="new" [(ngModel)]="newPassword" required minlength="12" maxlength="128" autocomplete="new-password"></label><p>{{ 'Changing your password signs you out of all sessions.' | t }}</p><button type="submit" class="btn btn-primary" [disabled]="busy || passwordForm.invalid">{{ 'Change password' | t }}</button></form>`,
styles:[`.card{margin-bottom:20px}label{display:flex;flex-direction:column;gap:8px;max-width:440px;margin-bottom:16px}input{width:100%}li{margin-block:8px}`] })
export class MerchantMyAccessComponent {
  labels=PERMISSION_LABELS;currentPassword='';newPassword='';error='';busy=false;
  constructor(public access:MerchantAccessService,private api:ApiService,private auth:MerchantAuthService,private router:Router){}
  changePassword():void{if(this.busy)return;this.busy=true;this.error='';this.api.put('merchant/session/password',{currentPassword:this.currentPassword,newPassword:this.newPassword}).subscribe({next:()=>{this.currentPassword='';this.newPassword='';this.auth.logout();this.access.session=null;this.router.navigateByUrl('/merchant/login');},error:e=>{this.busy=false;this.error=e?.error?.message||'Could not change password.';}});}
}
