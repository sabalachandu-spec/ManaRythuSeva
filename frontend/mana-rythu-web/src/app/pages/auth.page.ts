import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../core/api-error';
import { AuthService } from '../core/auth.service';
import { TranslationKey, TranslationService } from '../core/translations.service';

@Component({
  imports: [FormsModule, RouterLink],
  selector: 'app-auth-page',
  styleUrl: './auth.page.scss',
  templateUrl: './auth.page.html',
})
export class AuthPageComponent {
  protected readonly registerMode: boolean;
  protected readonly role = signal<'farmer' | 'buyer'>('farmer');
  protected readonly submitting = signal(false);
  protected readonly error = signal('');
  protected readonly form = {
    fullName: '',
    email: '',
    password: '',
  };

  constructor(
    private readonly auth: AuthService,
    private readonly route: ActivatedRoute,
    private readonly router: Router,
    private readonly translations: TranslationService,
  ) {
    this.registerMode = this.route.snapshot.routeConfig?.path === 'register';
    const requestedRole = this.route.snapshot.queryParamMap.get('role');
    if (requestedRole === 'buyer') {
      this.role.set('buyer');
    }
  }

  protected t(key: TranslationKey): string {
    return this.translations.translate(key);
  }

  protected submit(): void {
    if (this.submitting()) {
      return;
    }

    this.error.set('');
    this.submitting.set(true);
    const request = this.registerMode
      ? this.auth.register(
          this.form.email.trim(),
          this.form.password,
          this.form.fullName.trim(),
          this.role(),
        )
      : this.auth.login(this.form.email.trim(), this.form.password);

    request.subscribe({
      next: response => {
        this.auth.signIn(response);
        this.submitting.set(false);
        void this.router.navigate(['/portal', response.user.role, 'dashboard']);
      },
      error: (error: unknown) => {
        const fallback = this.registerMode ? this.t('registerError') : this.t('loginError');
        this.error.set(apiErrorMessage(error, fallback));
        this.submitting.set(false);
      },
    });
  }
}
