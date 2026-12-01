import { LocalDatePipe, LocalNumberPipe } from '../../core/i18n/format.pipe';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CatalogService } from '../../core/services/catalog.service';
import { CartService } from '../../core/services/cart.service';
import { AccountService } from '../../core/services/account.service';
import { ProductDetail, ProductVariant } from '../../core/models/api.models';
import { ProductReviewSummary } from '../../core/models/account.models';
import { StoreCurrencyPipe } from '../../core/pipes/store-currency.pipe';
import { ImageUrlPipe } from '../../core/pipes/image-url.pipe';
import { RuntimeService } from '../../core/services/runtime.service';

/**
 * Product detail page. Shows media, description, variant selector, stock, and
 * an add-to-cart control. The selected variant drives the displayed price.
 */
@Component({
  selector: 'app-product-detail',
  standalone: true,
  imports: [LocalDatePipe, LocalNumberPipe,TranslatePipe,CommonModule, FormsModule, RouterLink, StoreCurrencyPipe, ImageUrlPipe],
  templateUrl: './product-detail.component.html',
  styleUrl: './product-detail.component.css'
})
export class ProductDetailComponent implements OnInit {
  product: ProductDetail | null = null;
  selectedVariant: ProductVariant | null = null;
  imageIndex = 0;
  quantity = 1;
  added = false;
  editingCart = false;
  private originalVariantId: number | null = null;
  loading = false;
  error: string | null = null;

  // Reviews state.
  reviews: ProductReviewSummary | null = null;
  isLoggedIn = false;
  newRating = 5;
  newComment = '';
  reviewSubmitting = false;
  reviewError: string | null = null;
  reviewSuccess = false;

  constructor(
    private catalog: CatalogService,
    private cart: CartService,
    private account: AccountService,
    private route: ActivatedRoute,
    private router: Router,
    public runtime:RuntimeService
  ) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    this.isLoggedIn = this.account.isLoggedIn();
    this.loading = true;
    this.catalog.getProduct(id).subscribe({
      next: p => {
        this.product = p;
        // Default to the first variant when the product has variants.
        this.selectedVariant = p.variants.find(v => v.isActive && v.stockQuantity > 0)
          ?? p.variants.find(v => v.isActive) ?? null;
        const editVariant = this.route.snapshot.queryParamMap.get('cartVariant');
        if (editVariant !== null) {
          this.originalVariantId = editVariant === 'none' ? null : Number(editVariant);
          const line = this.cart.getLines().find(l => l.productId === p.id && (l.variantId ?? null) === this.originalVariantId);
          if (line) {
            this.editingCart = true;
            this.quantity = line.quantity;
            this.selectedVariant = p.variants.find(v => v.id === this.originalVariantId && v.isActive) ?? this.selectedVariant;
          }
        }
        this.loading = false;
      },
      error: () => {
        this.error = 'Product not found.';
        this.loading = false;
      }
    });
    this.loadReviews(id);
  }

  /** Loads the product's review summary (public). */
  loadReviews(productId: number): void {
    this.account.getProductReviews(productId).subscribe({
      next: summary => (this.reviews = summary),
      error: () => (this.reviews = null)
    });
  }

  /** Average rating rounded to a whole number of stars (0-5). */
  get roundedAverage(): number {
    return this.reviews ? Math.round(this.reviews.averageRating) : 0;
  }

  /** Renders a 1-5 rating as filled/empty stars. */
  stars(rating: number): string {
    const r = Math.max(0, Math.min(5, rating));
    return '★★★★★'.slice(0, r) + '☆☆☆☆☆'.slice(0, 5 - r);
  }

  /** Submits a new review for the current product (server gates to purchasers). */
  submitReview(): void {
    if (!this.product) {
      return;
    }
    this.reviewSubmitting = true;
    this.reviewError = null;
    this.reviewSuccess = false;
    this.account
      .createReview({ productId: this.product.id, rating: this.newRating, comment: this.newComment.trim() || null })
      .subscribe({
        next: () => {
          this.reviewSubmitting = false;
          this.reviewSuccess = true;
          this.newComment = '';
          this.newRating = 5;
          this.loadReviews(this.product!.id);
        },
        error: err => {
          this.reviewSubmitting = false;
          // Surface the server's gating message (not purchased / already reviewed).
          this.reviewError = err?.error?.message ?? 'Could not submit your review.';
        }
      });
  }

  /** Current price: the selected variant's price, else the base price. */
  get currentPrice(): number {
    if (this.selectedVariant) {
      return this.selectedVariant.price;
    }
    return this.product?.basePrice ?? 0;
  }

  get currentImage(): string | null {
    return this.gallery[this.imageIndex] || this.gallery[0] || null;
  }

  get gallery(): string[] {
    const variant = this.selectedVariant;
    if (variant?.imageUrls?.length) return variant.imageUrls;
    if (variant?.imageUrl) return [variant.imageUrl];
    return (this.product?.images || []).slice().sort((a, b) => a.sortOrder - b.sortOrder).map(i => i.url);
  }

  /**
   * Whether the product has any stock on hand. For variant products this reads
   * the selected variant's stock; otherwise the product-level stock. (FEAT-004
   * owns the full storefront variant UX; this keeps the page compiling.)
   */
  get inStock(): boolean {
    if (this.product?.hasVariants) {
      return (this.selectedVariant?.stockQuantity ?? 0) > 0;
    }
    return (this.product?.stockQuantity ?? 0) > 0;
  }

  selectVariant(v: ProductVariant): void {
    if (!v.isActive) return;
    this.selectedVariant = v;
    this.imageIndex = 0;
    if (!this.editingCart) this.quantity = 1;
  }

  get availableQuantity(): number {
    return this.product?.hasVariants ? (this.selectedVariant?.stockQuantity ?? 0) : (this.product?.stockQuantity ?? 0);
  }

  /** Adds the chosen product/variant/quantity to the cart. */
  addToCart(): void {
    if (!this.product || !this.inStock || this.quantity > this.availableQuantity) {
      return;
    }
    const variantId = this.product.hasVariants ? this.selectedVariant?.id ?? null : null;
    if (this.product.hasVariants && !variantId) return;
    if (this.editingCart) this.cart.remove(this.product.id, this.originalVariantId);
    this.cart.add(this.product.id, this.quantity, variantId);
    if (this.editingCart) {
      this.router.navigate(['/cart']);
      return;
    }
    this.added = true;
    setTimeout(() => (this.added = false), 2000);
  }

  goToCart(): void {
    this.router.navigate(['/cart']);
  }
}
