import { RuntimeService } from '../../../core/services/runtime.service';
import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MerchantAuthService } from '../../../core/services/merchant-auth.service';
import { ApiService } from '../../../core/services/api.service';
import { merchantPortalUrl } from './merchant-store-address';

/**
 * Merchant login page. Authenticates against api/auth/login and, on success,
 * navigates to the intended merchant destination (returnUrl) or the dashboard.
 */
@Component({
  selector: 'app-merchant-login',
  standalone: true,
  imports: [TranslatePipe,CommonModule, FormsModule, RouterLink],
  templateUrl: './merchant-login.component.html',
  styleUrl: './merchant-login.component.css'
})
export class MerchantLoginComponent {
  readonly runtime=inject(RuntimeService);
  username = '';
  password = '';
  submitting = false;
  error: string | null = null;
  storeAddress='';
  showPassword=false;
  stores:{name:string;host:string;code:string}[]=[];

  constructor(private auth: MerchantAuthService, private router: Router, private route: ActivatedRoute, private api:ApiService) {
    const code=new URLSearchParams(location.hash.slice(1)).get('entry');
    if(code&&!this.runtime.isPlatformHost){
      history.replaceState(null,'',location.pathname+location.search);
      this.submitting=true;
      this.auth.handoff(code).subscribe({next:()=>this.enter(),error:e=>{this.submitting=false;this.error=e.status===401?'Sign-in link expired. Please sign in again.':'Sign-in is temporarily unavailable. Please try again.';}});
    }
  }

  chooseStore(store:{host:string;code:string}):void{
    const url=merchantPortalUrl(store.host,location.port,this.route.snapshot.queryParamMap.get('returnUrl'));
    if(!url){this.error='Sign-in is temporarily unavailable. Please try again.';return;}
    location.assign(url+'#entry='+encodeURIComponent(store.code));
  }
  private enter():void{
    const target=this.route.snapshot.queryParamMap.get('returnUrl')??'/merchant/dashboard';
    this.router.navigateByUrl(/^\/merchant(?:\/|$)/.test(target)&&!target.includes('..')?target:'/merchant/dashboard');
  }

  /** Submits the credentials and redirects on success. */
  login(): void {
    if(this.submitting||!this.username.trim()||!this.password)return;
    this.submitting = true;
    this.error = null;
    if(this.runtime.isPlatformHost){
      this.stores=[];
      this.api.post<{stores:{name:string;host:string;code:string}[]}>('platform/merchant-entry',{username:this.username.trim(),password:this.password}).subscribe({
        next:r=>{this.password='';this.stores=r.stores;this.submitting=false;if(this.stores.length===1)this.chooseStore(this.stores[0]);},
        error:e=>{this.submitting=false;this.error=e.status===503?'Sign-in is temporarily unavailable. Please try again.':'Invalid credentials.';}
      });return;
    }
    this.auth.login({ username: this.username.trim(), password: this.password }).subscribe({
      next: () => {
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/merchant/dashboard';
        this.router.navigateByUrl(/^\/merchant(?:\/|$)/.test(returnUrl) && !returnUrl.includes('..') ? returnUrl : '/merchant/dashboard');
      },
      error: () => {
        this.submitting = false;
        this.error = 'Invalid credentials.';
      }
    });
  }
}
