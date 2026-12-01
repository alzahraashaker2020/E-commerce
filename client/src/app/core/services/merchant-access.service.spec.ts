import { of, throwError } from 'rxjs';
import { ApiService } from './api.service';
import { MerchantAccessService } from './merchant-access.service';

describe('Merchant permission navigation', () => {
  let api: jasmine.SpyObj<ApiService>; let access: MerchantAccessService;
  beforeEach(() => { api = jasmine.createSpyObj('ApiService', ['get']); access = new MerchantAccessService(api); });
  it('fails closed before loading and routes a catalog employee away from reports and staff management', async () => {
    expect(access.routeAllowed('products')).toBeFalse();
    api.get.and.returnValue(of({ isOwner: false, username: 'employee', roleName: 'Catalog', permissions: ['catalog.view'] }));
    await access.load(); expect(access.routeAllowed('products')).toBeTrue(); expect(access.routeAllowed('categories')).toBeFalse();
    expect(access.routeAllowed('dashboard')).toBeFalse(); expect(access.routeAllowed('staff')).toBeFalse(); expect(access.routeAllowed('new-unmapped-route')).toBeFalse();
    expect(access.landing).toBe('/merchant/products'); expect(access.can('catalog.manage')).toBeFalse();
  });
  it('preserves full owner access and clears it when reloading fails', async () => {
    api.get.and.returnValue(of({ isOwner: true, username: 'owner', roleName: 'Owner', permissions: [] }));
    await access.load(); expect(access.routeAllowed('staff')).toBeTrue(); expect(access.routeAllowed('operations')).toBeTrue();
    api.get.and.returnValue(throwError(() => new Error('revoked')));
    await expectAsync(access.load()).toBeRejected(); expect(access.owner).toBeFalse(); expect(access.routeAllowed('staff')).toBeFalse();
  });
  it('offers a safe account screen to an employee with no matching navigation permission', async () => {
    api.get.and.returnValue(of({ isOwner: false, username: 'employee', roleName: 'Custom', permissions: [] }));
    await access.load(); expect(access.landing).toBe('/merchant/my-access'); expect(access.routeAllowed('my-access')).toBeTrue();
  });
});
