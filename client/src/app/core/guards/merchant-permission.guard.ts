import { inject } from '@angular/core';
import { CanActivateChildFn, Router } from '@angular/router';
import { MerchantAccessService } from '../services/merchant-access.service';

export const merchantPermissionGuard: CanActivateChildFn = async route => {
  const access = inject(MerchantAccessService), router = inject(Router);
  try { await access.load(); }
  catch { return router.createUrlTree(['/merchant/login'], { queryParams: { accessUnavailable: 1 } }); }
  return access.routeAllowed(route.routeConfig?.path || '') ? true : router.parseUrl(access.landing);
};
