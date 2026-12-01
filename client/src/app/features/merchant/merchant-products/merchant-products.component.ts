import { TranslatePipe } from '../../../core/i18n/translate.pipe';
import { Component, OnInit, ViewChild, ElementRef } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MerchantService } from '../../../core/services/merchant.service';
import { StoreCurrencyPipe } from '../../../core/pipes/store-currency.pipe';
import { environment } from '../../../../environments/environment';
import { MerchantAccessService } from '../../../core/services/merchant-access.service';
import { RouterLink } from '@angular/router';
import { catalogCsv } from './catalog-export';

/**
 * Merchant products management: list all products, create/edit via a variant-aware
 * form (product flags, product-level stock OR specific size/color variant rows,
 * category + dependent subcategory dropdowns, and image uploads with preview),
 * delete, and apply a bulk price change to selected products.
 */
@Component({
  selector: 'app-merchant-products',
  standalone: true,
  imports: [RouterLink,TranslatePipe,CommonModule, FormsModule, StoreCurrencyPipe],
  templateUrl: './merchant-products.component.html',
  styleUrl: './merchant-products.component.css'
})
export class MerchantProductsComponent implements OnInit {
  products: any[] = [];
  categories: any[] = [];
  sizes: any[] = [];
  colors: any[] = [];
  loading = false;
  uploading = false;
  saving = false;
  savedNotice: string | null = null;
  error: string | null = null;

  // Inline create/edit form model.
  editing: any = null;
  form: any = this.blankForm();

  // The chosen top-level category id, driving the dependent subcategory list.
  parentCategoryId: number | null = null;

  // Bulk update state.
  selectedIds: Record<number, boolean> = {};
  bulkPrice: number | null = null;
  bulkAction: 'price'|'activate'|'deactivate' = 'price';
  formOpen = false;
  @ViewChild('editorHeading') editorHeading?: ElementRef<HTMLElement>;
  search = '';
  categoryFilter: number | null = null;
  activeFilter = '';
  stockFilter = '';
  sort = 'newest';
  page = 1;
  pageSize = 20;
  bulkSaving = false;
  listError = false;

  availableStock(p: any): number {
    return p.hasVariants ? (p.variants || []).filter((v: any) => v.isActive).reduce((sum: number, v: any) => sum + (v.stockQuantity || 0), 0) : (p.stockQuantity || 0);
  }
  get filteredProducts(): any[] {
    const search = this.search.trim().toLocaleLowerCase();
    return this.products.filter(p => (!search || [p.name, p.brand, p.slug, ...(p.variants || []).map((v: any) => v.sku)].some(v => String(v || '').toLocaleLowerCase().includes(search))) &&
      (this.categoryFilter === null || p.categoryId === this.categoryFilter) &&
      (!this.activeFilter || p.isActive === (this.activeFilter === 'active')) &&
      (!this.stockFilter || (this.stockFilter === 'available' ? this.availableStock(p) > 0 : this.availableStock(p) <= 0)))
      .sort((a, b) => this.sort === 'name' ? a.name.localeCompare(b.name) : this.sort === 'stock' ? this.availableStock(a) - this.availableStock(b) || a.id - b.id : b.id - a.id);
  }
  get totalPages(): number { return Math.max(1, Math.ceil(this.filteredProducts.length / this.pageSize)); }
  get pagedProducts(): any[] { return this.filteredProducts.slice((this.page - 1) * this.pageSize, this.page * this.pageSize); }
  get selectedCount(): number { return this.pagedProducts.filter(p => this.selectedIds[p.id]).length; }
  get firstResult(): number { return this.filteredProducts.length ? (this.page - 1) * this.pageSize + 1 : 0; }
  get lastResult(): number { return Math.min(this.page * this.pageSize, this.filteredProducts.length); }
  filterChanged(): void { this.page = 1; this.selectedIds = {}; }
  clearFilters(): void { this.search = ''; this.categoryFilter = null; this.activeFilter = ''; this.stockFilter = ''; this.sort = 'newest'; this.filterChanged(); }
  goToPage(page: number): void { if (page >= 1 && page <= this.totalPages) { this.page = page; this.selectedIds = {}; } }
  private focusEditor(): void { setTimeout(() => { this.editorHeading?.nativeElement.focus(); this.editorHeading?.nativeElement.scrollIntoView({ block: 'start', behavior: 'smooth' }); }); }

  exportCatalog(selected=false): void {
    if(this.loading||this.listError||this.bulkSaving||!this.access.can('catalog.view'))return;
    const products=selected?this.pagedProducts.filter(p=>this.selectedIds[p.id]):this.filteredProducts;
    if(!products.length)return;
    const csv=catalogCsv(products,id=>this.categories.find(c=>c.id===id)?.name||String(id));
    const url=URL.createObjectURL(new Blob([csv],{type:'text/csv;charset=utf-8'}));
    const link=document.createElement('a');link.href=url;link.download='catalog-'+(selected?'selected':'filtered')+'-'+new Date().toISOString().slice(0,10)+'.csv';
    document.body.appendChild(link);link.click();link.remove();setTimeout(()=>URL.revokeObjectURL(url),1000);
  }

  duplicate(p:any): void {
    if(!this.access.can('catalog.manage')||this.loading||this.saving||this.uploading||this.bulkSaving)return;
    this.startEdit(p);this.editing=null;this.form.name=p.name+' (copy)';this.form.slug='';this.form.isActive=false;
    this.form.stockQuantity=0;this.form.expectedStockQuantity=null;
    this.form.variants=this.form.variants.map((v:any)=>({...v,id:undefined,sku:'',stockQuantity:0,expectedStockQuantity:null}));
    this.error=null;this.savedNotice='Unsaved copy: review the name, link, SKUs and stock before saving. Costs are not copied.';
  }

  constructor(private merchant: MerchantService, public access: MerchantAccessService) {}

  ngOnInit(): void {
    // Load supporting data first so the dropdowns/variant pickers are ready.
    this.merchant.getSizes().subscribe({ next: list => (this.sizes = list) });
    this.merchant.getColors().subscribe({ next: list => (this.colors = list) });
    this.merchant.getMerchantCategories().subscribe({ next: list => (this.categories = list) });
    this.refresh();
  }

  blankForm(): any {
    return {
      name: '',
      brand: '',
      basePrice: 0,
      categoryId: null,
      descriptionHtml: '',
      isActive: true,
      slug: '',
      hasVariants: false,
      showStockQuantity: false,
      stockQuantity: 0,
      stockChangeReason: '',
      expectedStockQuantity: null,
      lowStockThreshold: 0,
      imageUrl: '',
      imageUrls: [],
      variants: []
    };
  }

  /** Top-level categories (for the parent dropdown). */
  get topLevelCategories(): any[] {
    return this.categories.filter(c => c.parentCategoryId == null);
  }

  /** Subcategories of the currently chosen parent (for the dependent dropdown). */
  get subCategories(): any[] {
    if (this.parentCategoryId == null) {
      return [];
    }
    return this.categories.filter(c => c.parentCategoryId === this.parentCategoryId);
  }

  refresh(): void {
    if (this.listError) this.error = null;
    this.listError = false;
    this.loading = true;
    this.merchant.getProducts().subscribe({
      next: list => {
        this.products = list;
        this.selectedIds = {};
        this.page = Math.min(this.page, this.totalPages);
        this.loading = false;
      },
      error: () => {
        this.error = 'Could not load products.';
        this.listError = true;
        this.loading = false;
      }
    });
  }

  startCreate(): void {
    if (this.uploading || this.saving || this.bulkSaving) return;
    this.formOpen = true;
    this.editing = null;
    this.parentCategoryId = null;
    this.form = this.blankForm();
    this.focusEditor();
  }

  startEdit(p: any): void {
    if (this.uploading || this.saving) return;
    this.formOpen = true;
    this.focusEditor();
    this.editing = p;
    this.form = {
      name: p.name,
      brand: p.brand,
      basePrice: p.basePrice,
      categoryId: p.categoryId,
      descriptionHtml: p.descriptionHtml,
      isActive: p.isActive,
      slug: p.slug,
      hasVariants: p.hasVariants,
      showStockQuantity: p.showStockQuantity,
      stockQuantity: p.stockQuantity ?? 0,
      stockChangeReason: '',
      expectedStockQuantity: p.stockQuantity ?? 0,
      lowStockThreshold: p.lowStockThreshold ?? 0,
      imageUrl: (p.images && p.images.length) ? p.images[0].url : '',
      imageUrls: (p.images || []).slice().sort((a: any, b: any) => a.sortOrder - b.sortOrder).map((img: any) => img.url),
      variants: (p.variants || []).map((v: any) => ({
        id: v.id,
        sizeId: v.sizeId ?? null,
        colorId: v.colorId ?? null,
        sku: v.sku ?? '',
        price: v.price,
        stockQuantity: v.stockQuantity,
        expectedStockQuantity: v.stockQuantity,
        lowStockThreshold: v.lowStockThreshold ?? 0,
        isActive: v.isActive,
        imageUrl: v.imageUrl ?? '',
        imageUrls: v.imageUrls?.length ? [...v.imageUrls] : (v.imageUrl ? [v.imageUrl] : [])
      }))
    };
    // Resolve the parent dropdown so the dependent subcategory list loads: if
    // the product's category is itself a subcategory, select its parent;
    // otherwise the category is top-level and is its own "parent" selection.
    const cat = this.categories.find(c => c.id === p.categoryId);
    this.parentCategoryId = cat?.parentCategoryId ?? cat?.id ?? null;
  }

  /** Adds an empty variant row to the form. */
  addVariant(): void {
    this.form.variants.push({
      sizeId: null,
      colorId: null,
      sku: '',
      price: this.form.basePrice ?? 0,
      stockQuantity: 0,
      lowStockThreshold: 0,
      isActive: true,
      imageUrl: '',
      imageUrls: []
    });
  }

  /** Removes the variant row at the given index. */
  removeVariant(index: number): void {
    if (this.uploading) return;
    this.form.variants.splice(index, 1);
  }

  /** Builds an absolute URL for previewing a stored relative upload path. */
  previewUrl(path: string | null | undefined): string {
    if (!path) {
      return '';
    }
    if (/^https?:\/\//i.test(path) || path.startsWith('assets/')) {
      return path;
    }
    // Relative upload path like /uploads/x.png — serve it from the API origin.
    const origin = environment.apiBaseUrl.replace(/\/api\/?$/, '');
    return path.startsWith('/') ? origin + path : origin + '/' + path;
  }

  onProductImage(event: Event): void { void this.uploadImages(event, this.form); }
  onVariantImage(event: Event, variant: any): void { void this.uploadImages(event, variant); }

  private async uploadImages(event: Event, target: any): Promise<void> {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files || []);
    if (!files.length || this.uploading) return;
    if (target.imageUrls.length + files.length > 20) {
      this.error = 'Maximum 20 images per product or variant.';
      input.value = '';
      return;
    }
    this.uploading = true;
    this.error = null;
    try {
      for (const file of files) {
        const res = await firstValueFrom(this.merchant.uploadImage(file));
        if (!res.success || !res.data) throw new Error(res.message || 'Upload failed.');
        target.imageUrls.push(res.data);
      }
    } catch (err: any) {
      this.error = err?.error?.message || err?.message || 'Upload failed. Already uploaded images are retained.';
    } finally {
      target.imageUrl = target.imageUrls[0] || '';
      this.uploading = false;
      input.value = '';
    }
  }

  removeImage(target: any, index: number): void {
    target.imageUrls.splice(index, 1);
    target.imageUrl = target.imageUrls[0] || '';
  }

  makePrimary(target: any, index: number): void {
    const [image] = target.imageUrls.splice(index, 1);
    target.imageUrls.unshift(image);
    target.imageUrl = image;
  }
  save(): void {
    if (this.uploading || this.saving) return;
    this.error = null;
    this.savedNotice = null;
    this.saving = true;
    const body = this.buildPayload();
    const op = this.editing
      ? this.merchant.updateProduct(this.editing.id, body)
      : this.merchant.createProduct(body);
    op.subscribe({
      next: saved => {
        this.saving = false;
        if (!saved?.id) {
          this.error = 'The server did not confirm saving the product. Your form has been kept.';
          return;
        }
        // Keep the saved ID on failure so retrying cannot create another product.
        this.editing = { id: saved.id };
        this.form.expectedStockQuantity = saved.stockQuantity;
        const actualImages = (saved.images || []).slice().sort((a: any, b: any) => a.sortOrder - b.sortOrder).map((i: any) => i.url);
        const matches = (a: string[], b: string[]) => JSON.stringify(a) === JSON.stringify(b);
        let imagesSaved = matches(actualImages, body.imageUrls);
        for (const variant of this.form.variants) {
          const actual = (saved.variants || []).find((v: any) => variant.id ? v.id === variant.id : v.sizeId === variant.sizeId && v.colorId === variant.colorId);
          if (actual) { variant.id = actual.id; variant.expectedStockQuantity = actual.stockQuantity; }
          if (body.hasVariants && (!actual || !matches(actual.imageUrls || [], variant.imageUrls))) imagesSaved = false;
        }
        if (!imagesSaved) {
          this.error = 'The server did not save all selected images. Your selections have been kept. Restart the backend with the latest version, then click Update.';
          return;
        }
        this.startCreate();
        this.formOpen = false;
        this.savedNotice = 'Product and images saved successfully.';
        this.refresh();
      },
      error: err => {
        this.saving = false;
        this.error = err?.error?.message ?? 'Save failed. Your images and form have been kept.';
      }
    });
  }

  /**
   * Assembles the ProductUpsertRequest payload: product flags/stock plus, when
   * HasVariants is true, the chosen variant rows only (no auto matrix).
   */
  private buildPayload(): any {
    return {
      name: this.form.name,
      slug: this.form.slug,
      brand: this.form.brand,
      basePrice: this.form.basePrice,
      categoryId: this.form.categoryId,
      descriptionHtml: this.form.descriptionHtml,
      imageUrl: this.form.imageUrl || '',
      imageUrls: [...this.form.imageUrls],
      isActive: this.form.isActive,
      hasVariants: this.form.hasVariants,
      showStockQuantity: this.form.showStockQuantity,
      stockQuantity: this.form.hasVariants ? 0 : this.form.stockQuantity,
      stockChangeReason: this.form.stockChangeReason || null,
      expectedStockQuantity: this.form.expectedStockQuantity ?? null,
      lowStockThreshold: this.form.hasVariants ? 0 : this.form.lowStockThreshold,
      variants: this.form.hasVariants
        ? this.form.variants.map((v: any) => ({
            id: v.id || null,
            sizeId: v.sizeId || null,
            colorId: v.colorId || null,
            sku: v.sku || null,
            price: v.price,
            stockQuantity: v.stockQuantity,
            expectedStockQuantity: v.expectedStockQuantity ?? null,
            lowStockThreshold: v.lowStockThreshold,
            isActive: v.isActive,
            imageUrl: v.imageUrl || null,
            imageUrls: [...v.imageUrls]
          }))
        : []
    };
  }

  remove(p: any): void {
    if (this.uploading) return;
    this.merchant.deleteProduct(p.id).subscribe({
      next: () => this.refresh(),
      error: () => (this.error = 'Delete failed.')
    });
  }

  /** Builds a readable stock label for the product table. */
  stockLabel(p: any): string {
    if (p.hasVariants) {
      const total = this.availableStock(p);
      return `${total} (variants)`;
    }
    return String(p.stockQuantity ?? 0);
  }

  applyBulk(): void {
    if (!this.access.can('catalog.manage') || this.bulkSaving || this.loading || this.saving || this.uploading) return;
    const ids = this.pagedProducts.filter(p => this.selectedIds[p.id]).map(p => p.id);
    if (!ids.length || (this.bulkAction==='price' && (this.bulkPrice === null || !Number.isFinite(this.bulkPrice) || this.bulkPrice<0))) {
      return;
    }
    this.bulkSaving = true;
    const body=this.bulkAction==='price'?{productIds:ids,newPrice:this.bulkPrice}:{productIds:ids,isActive:this.bulkAction==='activate'};
    this.merchant.bulkUpdateProducts(body).subscribe({
      next: () => {
        this.bulkSaving = false;
        this.selectedIds = {};
        this.bulkPrice = null;
        this.refresh();
      },
      error: () => { this.bulkSaving = false; this.error = 'Bulk update failed.'; }
    });
  }
}
