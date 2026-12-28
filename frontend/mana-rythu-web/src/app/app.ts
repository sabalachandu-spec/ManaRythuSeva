import { Component, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';
import { Language, TranslationKey, TranslationService } from './core/translations.service';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  templateUrl: './app.html',
})
export class App {
  protected readonly menuOpen = signal(false);

  constructor(
    protected readonly auth: AuthService,
    private readonly translations: TranslationService,
  ) {}

  protected t(key: TranslationKey): string {
    return this.translations.translate(key);
  }

  protected language(): Language {
    return this.translations.language();
  }

  protected setLanguage(language: Language): void {
    this.translations.setLanguage(language);
  }

  protected portalLink(role: string): string[] {
    return ['/portal', role, 'dashboard'];
  }
}
