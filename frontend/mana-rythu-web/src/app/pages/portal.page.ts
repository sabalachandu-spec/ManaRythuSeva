import { CurrencyPipe } from '@angular/common';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink, RouterLinkActive } from '@angular/router';
import { forkJoin } from 'rxjs';
import { apiErrorMessage } from '../core/api-error';
import {
  ApiService,
  BuyerOffer,
  Commodity,
  FarmerProfile,
  ProductListing,
  ProductListingRequest,
  PurchaseOrder,
} from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { TranslationKey, TranslationService } from '../core/translations.service';

interface PortalNavItem {
  key: TranslationKey;
  section: string;
  icon: string;
}

@Component({
  imports: [CurrencyPipe, FormsModule, RouterLink, RouterLinkActive],
  selector: 'app-portal-page',
  templateUrl: './portal.page.html',
})
export class PortalPageComponent implements OnInit {
  protected readonly section = signal('dashboard');
  protected readonly role = signal<'farmer' | 'buyer' | 'admin'>('farmer');
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly notice = signal('');
  protected readonly listings = signal<ProductListing[]>([]);
  protected readonly commodities = signal<Commodity[]>([]);
  protected readonly offers = signal<BuyerOffer[]>([]);
  protected readonly orders = signal<PurchaseOrder[]>([]);
  protected readonly profile = signal<FarmerProfile | null>(null);
  protected readonly filteredOrders = computed(() =>
    this.section() === 'transactions'
      ? this.orders().filter(order => order.status === 'delivered' || order.status === 'cancelled')
      : this.orders(),
  );
  protected readonly newListing = {
    commodityId: '',
    title: '',
    description: '',
    quantity: 1,
    unit: 'kg',
    pricePerUnit: 0,
  };

  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  constructor(
    protected readonly auth: AuthService,
    private readonly translations: TranslationService,
  ) {}

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(params => {
      const section = params.get('section') ?? 'product-details';
      this.section.set(section);
      this.role.set(this.auth.user()?.role ?? 'farmer');
      this.loadPage();
    });
  }

  protected t(key: TranslationKey): string {
    return this.translations.translate(key);
  }

  protected get pageTitle(): TranslationKey {
    const titles: Record<string, TranslationKey> = {
      dashboard: 'dashboard',
      products: 'myProducts',
      'add-product': 'addProduct',
      offers: 'buyerOffers',
      orders: 'myOrders',
      storage: 'storage',
      search: 'searchProducts',
      transactions: 'transactions',
      users: 'userApprovals',
      'product-approvals': 'productApprovals',
      quality: 'qualityChecks',
      monitoring: 'orderMonitoring',
      reports: 'reports',
    };
    return titles[this.section()] ?? 'dashboard';
  }

  protected get roleLabel(): TranslationKey {
    return this.role() === 'farmer' ? 'navFarmer' : this.role() === 'buyer' ? 'navBuyer' : 'navAdmin';
  }

  protected get navItems(): PortalNavItem[] {
    const common: PortalNavItem[] = [{ key: 'dashboard', section: 'dashboard', icon: '⌂' }];
    if (this.role() === 'farmer') {
      return [
        ...common,
        { key: 'myProducts', section: 'products', icon: '✳' },
        { key: 'addProduct', section: 'add-product', icon: '+' },
        { key: 'buyerOffers', section: 'offers', icon: '↔' },
        { key: 'myOrders', section: 'orders', icon: '▤' },
        { key: 'storage', section: 'storage', icon: '◫' },
      ];
    }
    if (this.role() === 'buyer') {
      return [
        ...common,
        { key: 'searchProducts', section: 'search', icon: '⌕' },
        { key: 'purchaseOrders', section: 'orders', icon: '▤' },
        { key: 'transactions', section: 'transactions', icon: '↗' },
      ];
    }

    return [
      ...common,
      { key: 'userApprovals', section: 'users', icon: '♙' },
      { key: 'productApprovals', section: 'product-approvals', icon: '✳' },
      { key: 'qualityChecks', section: 'quality', icon: '✓' },
      { key: 'orderMonitoring', section: 'monitoring', icon: '▤' },
      { key: 'reports', section: 'reports', icon: '▥' },
    ];
  }

  protected loadPage(): void {
    this.loading.set(true);
    this.error.set('');
    this.notice.set('');
    const role = this.role();
    const section = this.section();
    const userId = this.auth.user()?.id;

    if (section === 'storage' || section === 'users' || section === 'product-approvals' || section === 'quality') {
      this.loading.set(false);
      return;
    }

    if (section === 'add-product') {
      this.api.getCommodities().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: commodities => {
          this.commodities.set(commodities);
          this.loading.set(false);
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    if (section === 'offers') {
      this.api.getOffers().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: offers => {
          this.offers.set(offers);
          this.loading.set(false);
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    if (section === 'products' && role === 'farmer' && userId) {
      this.api.getMyListings().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: result => {
          this.listings.set(result);
          this.loading.set(false);
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    if (section === 'dashboard') {
      if (role === 'farmer' && userId) {
        forkJoin({
          profile: this.api.getFarmerProfile(userId),
          listings: this.api.getMyListings(),
          offers: this.api.getOffers(),
          orders: this.api.getOrders(),
        }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
          next: result => {
            this.profile.set(result.profile);
            this.listings.set(result.listings);
            this.offers.set(result.offers);
            this.orders.set(result.orders);
            this.loading.set(false);
          },
          error: (error: unknown) => this.fail(error),
        });
        return;
      }

      forkJoin({
        listings: this.api.getListings(),
        orders: this.api.getOrders(),
      }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: result => {
          this.listings.set(result.listings);
          this.orders.set(result.orders);
          this.loading.set(false);
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    if (section === 'products' || section === 'search') {
      this.api.getListings().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: listings => {
          this.listings.set(listings);
          this.loading.set(false);
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    if (section === 'reports') {
      forkJoin({
        listings: this.api.getListings(),
        orders: this.api.getOrders(),
      }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: result => {
          this.listings.set(result.listings);
          this.orders.set(result.orders);
          this.loading.set(false);
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    if (section === 'orders' || section === 'transactions' || section === 'monitoring') {
      this.api.getOrders().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
        next: orders => {
          this.orders.set(orders);
          this.loading.set(false);
        },
        error: (error: unknown) => this.fail(error),
      });
      return;
    }

    this.loading.set(false);
  }

  protected submitListing(): void {
    if (this.saving()) {
      return;
    }

    const request: ProductListingRequest = {
      commodityId: this.newListing.commodityId,
      title: this.newListing.title.trim(),
      description: this.newListing.description.trim() || undefined,
      quantity: Number(this.newListing.quantity),
      unit: this.newListing.unit.trim(),
      pricePerUnit: Number(this.newListing.pricePerUnit),
      status: 'active',
      images: [],
    };
    if (!request.commodityId || !request.title || request.quantity <= 0 || request.pricePerUnit < 0) {
      return;
    }

    this.error.set('');
    this.notice.set('');
    this.saving.set(true);
    this.api.createListing(request).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: listing => {
        this.listings.update(items => [listing, ...items]);
        this.newListing.title = '';
        this.newListing.description = '';
        this.newListing.quantity = 1;
        this.newListing.pricePerUnit = 0;
        this.notice.set(this.t('listingSaved'));
        this.saving.set(false);
      },
      error: (error: unknown) => {
        this.error.set(apiErrorMessage(error, this.t('listingError')));
        this.saving.set(false);
      },
    });
  }

  protected decideOffer(offer: BuyerOffer, status: 'accepted' | 'rejected'): void {
    this.api.decideOffer(offer.id, status).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: updated => {
        this.offers.update(items => items.map(item => item.id === updated.id ? updated : item));
        this.notice.set(this.t(status === 'accepted' ? 'offerAccepted' : 'offerRejected'));
      },
      error: (error: unknown) => this.error.set(apiErrorMessage(error, this.t('offerError'))),
    });
  }

  protected updateOrder(order: PurchaseOrder, status: 'confirmed' | 'in_transit' | 'delivered' | 'cancelled'): void {
    this.api.updateOrderStatus(order.id, status).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: updated => {
        this.orders.update(items => items.map(item => item.id === updated.id ? updated : item));
        this.notice.set(status === 'cancelled'
          ? this.t('cancelOrder')
          : this.t('orderStatusUpdated') + ' ' + this.tStatus(status));
        if (status === 'cancelled') {
          this.loadPage();
        }
      },
      error: (error: unknown) => this.error.set(apiErrorMessage(error, this.t('orderError'))),
    });
  }

  protected orderAction(order: PurchaseOrder): { status: 'confirmed' | 'in_transit' | 'delivered' | 'cancelled'; label: TranslationKey } | null {
    if (this.role() === 'buyer' && order.status === 'pending') {
      return { status: 'cancelled', label: 'cancelOrder' };
    }
    if (this.role() === 'farmer' || this.role() === 'admin') {
      if (order.status === 'pending') {
        return { status: 'confirmed', label: 'confirmOrder' };
      }
      if (order.status === 'confirmed') {
        return { status: 'in_transit', label: 'shipOrder' };
      }
      if (order.status === 'in_transit') {
        return { status: 'delivered', label: 'deliverOrder' };
      }
    }
    return null;
  }

  protected isPending(offer: BuyerOffer): boolean {
    return offer.status === 'pending';
  }

  protected tStatus(status: string): string {
    const statusKeys: Record<string, TranslationKey> = {
      active: 'active',
      accepted: 'statusAccepted',
      cancelled: 'statusCancelled',
      confirmed: 'statusConfirmed',
      delivered: 'statusDelivered',
      draft: 'draft',
      expired: 'statusExpired',
      inactive: 'statusInactive',
      in_transit: 'statusInTransit',
      pending: 'statusPending',
      rejected: 'statusRejected',
      sold: 'statusSold',
      withdrawn: 'statusWithdrawn',
    };
    const key = statusKeys[status];
    return key ? this.t(key) : status;
  }

  protected formatDate(value: string): string {
    return new Intl.DateTimeFormat(
      this.translations.language() === 'te' ? 'te-IN' : 'en-IN',
      { day: 'numeric', month: 'short', year: 'numeric' },
    ).format(new Date(value));
  }

  protected isActiveOrder(order: PurchaseOrder): boolean {
    return order.status === 'pending' || order.status === 'confirmed' || order.status === 'in_transit';
  }

  protected sumQuantity(total: number, item: PurchaseOrder['items'][number]): number {
    return total + item.quantity;
  }

  protected get today(): string {
    return new Date().toISOString();
  }

  protected get totalOrderValue(): number {
    return this.orders().reduce((total, order) => total + order.subtotal, 0);
  }

  protected reload(): void {
    this.loadPage();
  }

  private fail(error: unknown): void {
    this.error.set(apiErrorMessage(error, this.t('loadError')));
    this.loading.set(false);
  }
}
