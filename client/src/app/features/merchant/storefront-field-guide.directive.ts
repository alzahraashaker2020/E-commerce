import {Directive,DoCheck,ElementRef,OnDestroy,inject} from '@angular/core';
import {NgControl,NgForm} from '@angular/forms';
import {LanguageService} from '../../core/i18n/language.service';
@Directive({standalone:true,selector:'input[ngModel],textarea[ngModel],select[ngModel]'})
export class StorefrontFieldGuideDirective implements DoCheck,OnDestroy{
 private control=inject(NgControl,{self:true,optional:true});private form=inject(NgForm,{optional:true});private language=inject(LanguageService);private el=inject(ElementRef<HTMLInputElement>);
 private badge?:HTMLElement;private hint?:HTMLElement;private error?:HTMLElement;private static nextId=0;
 ngDoCheck():void{
 const input=this.el.nativeElement;if(['checkbox','radio'].includes(input.type))return;const label=input.closest('label');if(!label)return;
 if(!this.badge){this.badge=document.createElement('span');this.badge.className='field-status';label.insertBefore(this.badge,input);this.hint=document.createElement('small');this.hint.className='field-hint';this.hint.id='store-help-'+(++StorefrontFieldGuideDirective.nextId);label.append(this.hint);this.error=document.createElement('small');this.error.className='field-error';this.error.id=this.hint.id+'-error';this.error.setAttribute('role','alert');label.append(this.error);input.setAttribute('aria-describedby',this.hint.id+' '+this.error.id);}
 const t=(s:string)=>String(this.language.text(s));this.badge.textContent=t(input.required?'Required':'Optional');
 const hint=input.name==='whatsapp'?'Country code and number, digits only. Example: 201000000000':input.type==='email'?'Example: hello@yourstore.com':input.type==='url'?'Paste the full link starting with https://':input.required?'Complete this field before saving.':'You can leave this field empty.';
 this.hint!.textContent=t(hint)+(input.maxLength>0?' · '+t('Maximum characters')+': '+input.maxLength:'');
 const errors=this.control?.errors;const show=!!errors&&(!!this.control?.touched||!!this.control?.dirty||!!this.form?.submitted);const message=errors?.['required']?'This field is required.':errors?.['email']?'Enter a valid email address.':errors?.['pattern']?'Check the format shown below this field.':errors?.['min']?'Enter zero or a positive amount.':'Check this field before saving.';this.error!.textContent=show?t(message):'';this.error!.hidden=!show;input.setAttribute('aria-invalid',show?'true':'false');
 }
 ngOnDestroy():void{this.badge?.remove();this.hint?.remove();this.error?.remove();}
}