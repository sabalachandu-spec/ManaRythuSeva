import { HttpInterceptorFn } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService, AuthResponse, UserResponse } from './api.service';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly session = this.restoreSession();

  readonly user = signal<UserResponse | null>(this.session?.user ?? null);
  readonly token = signal<string | null>(this.session?.token ?? null);

  signIn(response: AuthResponse): void {
    this.user.set(response.user);
    this.token.set(response.accessToken);
    sessionStorage.setItem('mana-session', JSON.stringify({
      user: response.user,
      token: response.accessToken,
    }));
  }

  login(email: string, password: string) {
    return this.api.login({ email, password });
  }

  register(email: string, password: string, fullName: string, role: 'farmer' | 'buyer') {
    return this.api.register({ email, password, fullName, role });
  }

  logout(): void {
    this.user.set(null);
    this.token.set(null);
    sessionStorage.removeItem('mana-session');
    void this.router.navigateByUrl('/');
  }

  private restoreSession(): { token: string; user: UserResponse } | null {
    const stored = sessionStorage.getItem('mana-session');
    if (!stored) {
      return null;
    }

    try {
      const session = JSON.parse(stored) as { token?: unknown; user?: unknown };
      if (typeof session.token === 'string' && this.isUserResponse(session.user)) {
        return {
          token: session.token,
          user: session.user,
        };
      }
    } catch {
      sessionStorage.removeItem('mana-session');
      return null;
    }

    sessionStorage.removeItem('mana-session');
    return null;
  }

  private isUserResponse(value: unknown): value is UserResponse {
    if (
      typeof value !== 'object' ||
      value === null ||
      !('id' in value) ||
      !('email' in value) ||
      !('fullName' in value) ||
      !('phone' in value) ||
      !('role' in value)
    ) {
      return false;
    }

    return typeof value.id === 'string' &&
      typeof value.email === 'string' &&
      typeof value.fullName === 'string' &&
      (typeof value.phone === 'string' || value.phone === null) &&
      (value.role === 'farmer' || value.role === 'buyer' || value.role === 'admin');
  }
}

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const token = inject(AuthService).token();
  if (!token) {
    return next(request);
  }

  return next(request.clone({
    setHeaders: { Authorization: `Bearer ${token}` },
  }));
};
