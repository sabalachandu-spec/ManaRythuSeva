import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { apiErrorMessage } from '../core/api-error';
import { ApiService, Commodity, ProductListing } from '../core/api.service';
import { TranslationKey, TranslationService } from '../core/translations.service';

@Component({
  imports: [FormsModule, RouterLink],
  selector: 'app-catalog-page',
  templateUrl: './catalog.page.html',
})
export class CatalogPageComponent implements OnInit {
  protected readonly search = signal('');
  protected readonly category = signal('');
  protected readonly commodities = signal<Commodity[]>([]);
  protected readonly listings = signal<ProductListing[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly categories = computed(() =>
    [...new Set(this.commodities().map(item => item.category).filter((value): value is string => !!value))]
      .sort((left, right) => left.localeCompare(right)),
  );
  protected readonly filteredListings = computed(() => {
    const query = this.search().trim().toLocaleLowerCase();
    const selectedCategory = this.category();
    const commoditiesById = new Map(this.commodities().map(item => [item.id, item]));

    return this.listings().filter(listing => {
      const commodity = commoditiesById.get(listing.commodityId);
      const matchesCategory = !selectedCategory || commodity?.category === selectedCategory;
      const searchableText = `${listing.title} ${listing.commodityName} ${commodity?.category ?? ''}`
        .toLocaleLowerCase();
      return matchesCategory && (!query || searchableText.includes(query));
    });
  });

  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  constructor(private readonly translations: TranslationService) {}

  ngOnInit(): void {
    this.route.queryParamMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(params => this.search.set(params.get('search') ?? ''));
    this.load();
  }

  protected t(key: TranslationKey): string {
    return this.translations.translate(key);
  }

  protected formatPrice(value: number): string {
    return new Intl.NumberFormat('en-IN', {
      style: 'currency',
      currency: 'INR',
      maximumFractionDigits: 2,
    }).format(value);
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set('');
    forkJoin({
      commodities: this.api.getCommodities(),
      listings: this.api.getListings(),
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: result => {
        this.commodities.set(result.commodities);
        this.listings.set(result.listings);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(apiErrorMessage(error, this.t('loadError')));
        this.loading.set(false);
      },
    });
  }
}
