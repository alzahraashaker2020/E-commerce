import { Subject } from 'rxjs';
import { MerchantProductsComponent } from './merchant-products.component';
import { MerchantService } from '../../../core/services/merchant.service';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';

describe('Merchant catalog browsing', () => {
  let component: MerchantProductsComponent;
  let merchant: jasmine.SpyObj<MerchantService>;
  beforeEach(() => {
    merchant = jasmine.createSpyObj('MerchantService', ['bulkUpdateProducts', 'updateProduct']);
    component = new MerchantProductsComponent(merchant, { can: () => true } as unknown as MerchantAccessService);
    component.products = [
      { id: 1, name: 'Cotton set', categoryId: 1, brand: 'Junior', isActive: true, hasVariants: false, stockQuantity: 3 },
      { id: 2, name: 'Pajamas', categoryId: 2, isActive: true, hasVariants: true, stockQuantity: 999, variants: [{ sku: 'NIGHT-BLUE', isActive: true, stockQuantity: 0 }, { sku: 'NIGHT-RED', isActive: false, stockQuantity: 20 }] },
      { id: 3, name: 'Baby top', categoryId: 1, isActive: false, hasVariants: false, stockQuantity: 5 }
    ];
  });
  it('searches variant SKU case-insensitively and combines category/activity filters', () => {
    component.search = 'night-blue'; expect(component.filteredProducts.map(p => p.id)).toEqual([2]);
    component.categoryFilter = 1; expect(component.filteredProducts).toEqual([]);
    component.clearFilters(); component.activeFilter = 'inactive'; expect(component.filteredProducts.map(p => p.id)).toEqual([3]);
  });
  it('uses only active variant stock and ignores the parent stock of variant products', () => {
    expect(component.stockLabel(component.products[1])).toBe('0 (variants)');
    component.stockFilter = 'empty'; expect(component.filteredProducts.map(p => p.id)).toEqual([2]);
    component.stockFilter = 'available'; expect(component.filteredProducts.map(p => p.id)).toEqual([3, 1]);
  });
  it('sends the original product stock separately from the newly edited quantity', () => {
    merchant.updateProduct.and.returnValue(new Subject<any>());
    component.startEdit(component.products[0]); component.form.stockQuantity = 9; component.form.stockChangeReason = 'Count correction'; component.save();
    expect(merchant.updateProduct).toHaveBeenCalledWith(1, jasmine.objectContaining({ stockQuantity: 9, expectedStockQuantity: 3, stockChangeReason: 'Count correction' }));
  });
  it('keeps an original stock snapshot for each edited variant', () => {
    merchant.updateProduct.and.returnValue(new Subject<any>());
    component.startEdit(component.products[1]); component.form.variants[0].stockQuantity = 5; component.save();
    expect(merchant.updateProduct).toHaveBeenCalledWith(2, jasmine.objectContaining({ variants: jasmine.arrayContaining([jasmine.objectContaining({ sku: 'NIGHT-BLUE', stockQuantity: 5, expectedStockQuantity: 0 })]) }));
  });
  it('clears selections when paging or filtering and sends only visible selected IDs', () => {
    component.pageSize = 1; component.selectedIds = { 3: true }; component.goToPage(2);
    expect(component.selectedCount).toBe(0); component.selectedIds = { 1: true, 2: true, 3: true };
    component.bulkPrice = 100; const request = new Subject<any>(); merchant.bulkUpdateProducts.and.returnValue(request);
    component.applyBulk(); component.applyBulk();
    expect(merchant.bulkUpdateProducts).toHaveBeenCalledOnceWith({ productIds: [2], newPrice: 100 });
    request.error(new Error('offline')); expect(component.error).toBe('Bulk update failed.'); expect(component.bulkSaving).toBeFalse();
    component.filterChanged(); expect(component.page).toBe(1); expect(component.selectedCount).toBe(0);
  });
  it('copies into an inactive unsaved draft without IDs, stock, SKU or cost and leaves the original unchanged',()=>{
    const original={id:20,name:'Set',isActive:true,slug:'set',categoryId:1,hasVariants:true,stockQuantity:999,unitCost:123,images:[{url:'one.png',sortOrder:0}],variants:[{id:21,sku:'ORIGINAL',stockQuantity:7,sizeId:1,colorId:1,imageUrls:['red.png']}]};
    const before=JSON.stringify(original);component.duplicate(original);
    expect(component.editing).toBeNull();expect(component.form.isActive).toBeFalse();expect(component.form.slug).toBe('');expect(component.form.stockQuantity).toBe(0);expect(component.form.unitCost).toBeUndefined();
    expect(component.form.variants[0].id).toBeUndefined();expect(component.form.variants[0].sku).toBe('');expect(component.form.variants[0].stockQuantity).toBe(0);expect(component.form.variants[0].expectedStockQuantity).toBeNull();
    component.form.imageUrls.push('two.png');component.form.variants[0].imageUrls.push('second.png');expect(JSON.stringify(original)).toBe(before);expect(merchant.updateProduct).not.toHaveBeenCalled();
  });
  it('sends activation independently from a stale price field and denies tools to catalog readers',()=>{
    component.selectedIds={3:true};component.bulkPrice=99;component.bulkAction='deactivate';merchant.bulkUpdateProducts.and.returnValue(new Subject<any>());component.applyBulk();
    expect(merchant.bulkUpdateProducts).toHaveBeenCalledOnceWith({productIds:[3],isActive:false});
    component.bulkSaving=false;component.access={can:()=>false} as unknown as MerchantAccessService;merchant.bulkUpdateProducts.calls.reset();component.applyBulk();component.duplicate(component.products[0]);expect(merchant.bulkUpdateProducts).not.toHaveBeenCalled();expect(component.formOpen).toBeFalse();
  });
});
