import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, defer, finalize, map, of, shareReplay, tap, throwError } from 'rxjs';

import { MicrosoftLogin } from './microsoft-login.service';

/** Exactly what POST /api/auth/login returns. */
interface LoginResponse {
  readonly access_token: string;
  readonly refresh_token: string;
  readonly expires_in: number;
}

interface Tokens {
  readonly access: string;
  /** null after a Microsoft login: Microsoft's library keeps that refresh token itself. */
  readonly refresh: string | null;
}

const STORAGE_KEY = 'quotes.tokens';

/** The tokens this tab saved earlier, if any. */
function savedTokens(): Tokens | null {
  try {
    return JSON.parse(sessionStorage.getItem(STORAGE_KEY) ?? 'null');
  } catch {
    return null;
  }
}

const toTokens = (response: LoginResponse): Tokens => ({ access: response.access_token, refresh: response.refresh_token });

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly microsoft = inject(MicrosoftLogin);

  // Also saved in sessionStorage: a reload keeps you logged in, and closing the tab forgets them.
  // The price: any script running on this page could read them.
  private readonly tokens = signal<Tokens | null>(savedTokens());
  readonly token = computed(() => this.tokens()?.access ?? null);
  readonly signedIn = computed(() => this.tokens() !== null);

  private refreshing: Observable<void> | null = null;

  login(email: string, password: string): Observable<void> {
    return this.http.post<LoginResponse>('/api/auth/login', { email, password }).pipe(
      map((response) => this.save(toTokens(response))),
    );
  }

  /** Logged in on Microsoft's page: from here on the app works the same as after our own login. */
  useMicrosoftToken(access: string): void {
    this.save({ access, refresh: null });
  }

  /**
   * Get a new access token: from Microsoft after a Microsoft login, else from our API. Our refresh token works
   * only once: sending it twice makes the API revoke the whole token family. So callers that come while a refresh
   * is running share that one.
   */
  refresh(): Observable<void> {
    const old = this.tokens();
    if (!old) return throwError(() => new Error('Not signed in'));

    const renewed: Observable<Tokens> =
      old.refresh === null
        ? defer(() => this.microsoft.renew()).pipe(map((access) => ({ access, refresh: null })))
        : this.http.post<LoginResponse>('/api/auth/refresh', { refresh_token: old.refresh }).pipe(map(toTokens));

    this.refreshing ??= renewed.pipe(
      tap((tokens) => {
        if (this.tokens() === old) this.save(tokens); // not if the user logged out meanwhile
      }),
      map(() => undefined),
      finalize(() => (this.refreshing = null)),
      shareReplay(1),
    );
    return this.refreshing;
  }

  /** Forget the tokens here without telling the server (used when the server has already refused them). */
  signOut(): void {
    this.tokens.set(null);
    sessionStorage.removeItem(STORAGE_KEY);
  }

  /**
   * Log out: forget the tokens at once, then ask the API to revoke the refresh token.
   * Emits false when the server could not be told, so the caller can say so.
   */
  logout(): Observable<boolean> {
    const old = this.tokens();
    this.signOut();
    if (!old) return of(true);

    const told: Observable<unknown> =
      old.refresh === null ? defer(() => this.microsoft.forget()) : this.http.post('/api/auth/logout', { refresh_token: old.refresh });
    return told.pipe(
      map(() => true),
      catchError(() => of(false)),
    );
  }

  private save(tokens: Tokens): void {
    this.tokens.set(tokens);
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(tokens));
  }
}
