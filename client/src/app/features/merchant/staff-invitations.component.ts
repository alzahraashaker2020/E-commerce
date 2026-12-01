import {Component,Input} from '@angular/core';import {CommonModule} from '@angular/common';import {FormsModule} from '@angular/forms';import {RouterLink} from '@angular/router';import {TranslatePipe} from '../../core/i18n/translate.pipe';import {LocalDatePipe} from '../../core/i18n/format.pipe';import {ApiService} from '../../core/services/api.service';
@Component({selector:'app-staff-invitations',standalone:true,imports:[CommonModule,FormsModule,RouterLink,TranslatePipe,LocalDatePipe],templateUrl:'./staff-invitations.component.html',styleUrl:'./promotion-tools.component.css'})
export class StaffInvitationsComponent{
 @Input() roles:{id:string;name:string}[]=[];rows:any[]=[];form={email:'',roleId:'',days:3};busy=false;error='';notice='';constructor(private api:ApiService){this.load();}
 load(){this.api.get<any[]>('merchant/staff/invitations').subscribe({next:r=>this.rows=r,error:e=>this.error=e?.error?.message||'Could not load invitations.'});}
 send(){if(this.busy)return;this.busy=true;this.error='';this.notice='';this.api.post('merchant/staff/invitations',this.form).subscribe({next:()=>{this.busy=false;this.notice='Invitation queued. Delivery depends on sender settings.';this.form.email='';this.load();},error:e=>{this.busy=false;this.error=e?.error?.message||'Could not prepare invitation.';}});}
 resend(r:any){this.form={email:r.email,roleId:r.roleId,days:3};this.send();}
 revoke(id:string){if(this.busy)return;this.busy=true;this.api.delete('merchant/staff/invitations/'+id).subscribe({next:()=>{this.busy=false;this.load();},error:()=>{this.busy=false;this.error='Could not revoke invitation.';}});}
}
