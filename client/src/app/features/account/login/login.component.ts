import { RuntimeService } from '../../../core/services/runtime.service';
import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AccountService } from '../../../core/services/account.service';

/**
 * Customer login page: local email/password login. Social
 * sign-in remains unavailable until provider verification is configured. Navigates to the intended destination (returnUrl)
 * or the account area.
 */
@Component({
  selector: 'app-login',
  standalone: true,
  imports: [TranslatePipe,CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css'
})
export class LoginComponent {
  readonly runtime=inject(RuntimeService);
  email = '';
  password = '';
  submitting = false;
  error: string | null = null;
  showPassword=false;

  constructor(private account: AccountService, private router: Router, private route: ActivatedRoute) {}

  /** Local email/password login. */
  login(): void {
    if(this.submitting||!this.email.trim()||!this.password)return;
    this.submitting = true;
    this.error = null;
    this.account.login({ email: this.email.trim(), password: this.password }).subscribe({
      next: () => this.redirect(),
      error: () => {
        this.submitting = false;
        this.error = 'Invalid email or password.';
      }
    });
  }

  private redirect(): void {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl') ?? '/account';
    this.router.navigateByUrl(/^\/(?:account(?:\/|$)|checkout(?:[?#]|$)|cart(?:[?#]|$))/.test(returnUrl) && !returnUrl.includes('..') ? returnUrl : '/account/orders');
  }
}
