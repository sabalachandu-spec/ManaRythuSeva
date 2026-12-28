import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../core/api-error';
import { ApiService, ProductListing } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { TranslationKey, TranslationService } from '../core/translations.service';

@Component({
  imports: [CurrencyPipe, FormsModule, RouterLink],
  selector: 'app-product-page',
  styleUrl: './product.page.scss',
  templateUrl: './product.page.html',
})
export class ProductPageComponent implements OnInit {
  protected readonly listing = signal<ProductListing | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly offerError = signal('');
  protected readonly offerSuccess = signal(false);
  protected readonly sendingOffer = signal(false);
  protected readonly offer = { quantity: 1, price: 0, message: '' };

  private readonly api = inject(ApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  constructor(
    protected readonly auth: AuthService,
    private readonly translations: TranslationService,
  ) {}

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set(this.t('loadError'));
      this.loading.set(false);
      return;
    }

    this.api.getListing(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: listing => {
        this.listing.set(listing);
        this.offer.quantity = Math.min(1, listing.quantity);
        this.offer.price = listing.pricePerUnit;
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.error.set(apiErrorMessage(error, this.t('loadError')));
        this.loading.set(false);
      },
    });
  }

  protected t(key: TranslationKey): string {
    return this.translations.translate(key);
  }

  protected submitOffer(): void {
    const listing = this.listing();
    if (!listing || this.sendingOffer() || this.offer.quantity <= 0 || this.offer.price < 0) {
      return;
    }

    this.offerError.set('');
    this.offerSuccess.set(false);
    this.sendingOffer.set(true);
    this.api.createOffer(listing.id, {
      offeredQuantity: this.offer.quantity,
      offeredPricePerUnit: this.offer.price,
      message: this.offer.message.trim() || undefined,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.offerSuccess.set(true);
        this.sendingOffer.set(false);
      },
      error: (error: unknown) => {
        this.offerError.set(apiErrorMessage(error, this.t('offerSendError')));
        this.sendingOffer.set(false);
      },
    });
  }
}
