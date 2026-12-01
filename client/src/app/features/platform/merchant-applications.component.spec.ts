import {TestBed} from '@angular/core/testing';
import {of, throwError} from 'rxjs';
import {ApiService} from '../../core/services/api.service';
import {MerchantApplicationsComponent} from './merchant-applications.component';

describe('Merchant approval storage options', () => {
  function setup(automatic: boolean, fail = false) {
    const row: any = {id: 'fixture', version: 3, state: 'Pending'};
    const api = jasmine.createSpyObj('ApiService', ['get', 'post']);
    api.get.and.callFake((path: string) => path.endsWith('/options')
      ? fail ? throwError(() => new Error('Unavailable')) : of({automaticStorage: automatic})
      : of([row]));
    api.post.and.returnValue(of({}));
    TestBed.configureTestingModule({providers: [{provide: ApiService, useValue: api}]});
    const component = TestBed.runInInjectionContext(() => new MerchantApplicationsComponent());
    return {component, api, row};
  }
  it('sends no manually entered reference in automatic mode', () => {
    const {component, api, row} = setup(true);
    component.drafts[row.id].host = 'fixture.localhost';
    component.drafts[row.id].connectionKey = 'stale-reference';
    component.approve(row);
    expect(api.post).toHaveBeenCalledWith('platform/onboarding/applications/fixture/approve', jasmine.objectContaining({version: 3, host: 'fixture.localhost', connectionKey: ''}));
  });
  it('retains configured references in separate database mode', () => {
    const {component, api, row} = setup(false);
    component.drafts[row.id].connectionKey = 'ConfiguredStore';
    component.approve(row);
    expect(api.post).toHaveBeenCalledWith(jasmine.any(String), jasmine.objectContaining({connectionKey: 'ConfiguredStore'}));
  });
  it('blocks approval if storage options cannot be loaded', () => {
    const {component, api, row} = setup(true, true);
    component.approve(row);
    expect(component.optionsReady).toBeFalse();
    expect(api.post).not.toHaveBeenCalled();
  });
});
