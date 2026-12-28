import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslationKey, TranslationService } from '../core/translations.service';

@Component({
  imports: [RouterLink],
  selector: 'app-home-page',
  templateUrl: './home.page.html',
})
export class HomePageComponent {
  constructor(private readonly translations: TranslationService) {}

  protected t(key: TranslationKey): string {
    return this.translations.translate(key);
  }
}
