import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslationKey, TranslationService } from '../core/translations.service';

@Component({
  imports: [RouterLink],
  selector: 'app-about-page',
  styleUrl: './about.page.scss',
  templateUrl: './about.page.html',
})
export class AboutPageComponent {
  constructor(private readonly translations: TranslationService) {}

  protected t(key: TranslationKey): string {
    return this.translations.translate(key);
  }
}
