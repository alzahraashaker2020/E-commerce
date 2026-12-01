import { inject } from '@angular/core';
import { HttpInterceptorFn } from '@angular/common/http';
import { LanguageService } from '../i18n/language.service';
import { environment } from '../../../environments/environment';
export const languageInterceptor:HttpInterceptorFn=(req,next)=>{if(!req.url.startsWith(environment.apiBaseUrl+'/'))return next(req);const headers:Record<string,string>={'Accept-Language':inject(LanguageService).language};if(/^\/(offers|checkout)(?:[/?]|$)/.test(req.url.slice(environment.apiBaseUrl.length))){try{const key='shop_offer_visit:'+location.hostname;let visitor=sessionStorage.getItem(key);if(!visitor||!/^[a-f0-9]{32}$/.test(visitor)){visitor=crypto.randomUUID().replace(/-/g,'');sessionStorage.setItem(key,visitor);}headers['X-Offer-Visitor']=visitor;}catch{}}return next(req.clone({setHeaders:headers}));};
