import { of, throwError } from 'rxjs';
import { MerchantSetupComponent } from './merchant-setup.component';
import { ApiService } from '../../../core/services/api.service';
import { RuntimeService } from '../../../core/services/runtime.service';

describe('Store setup checks', () => {
  it('uses actual responses, refreshes changed checks and hides commerce-only steps in catalog mode', () => {
    const api = jasmine.createSpyObj<ApiService>('ApiService', ['get']);
    const runtime = { commerceEnabled: true };
    api.get.and.returnValue(of({ categories: true, products: true, stock: false, currency: true, shipping: false }));
    const component = new MerchantSetupComponent(api, runtime as RuntimeService);
    component.ngOnInit();
    expect(component.completed).toBe(3); expect(component.steps.length).toBe(5);
    runtime.commerceEnabled = false;
    expect(component.steps.length).toBe(2); expect(component.completed).toBe(2);
    api.get.and.returnValue(throwError(() => new Error('offline'))); component.load();
    expect(component.checks).toBeNull(); expect(component.error).toBeTrue();
    expect(component.completed).toBe(0); component.ngOnDestroy();
  });
});
