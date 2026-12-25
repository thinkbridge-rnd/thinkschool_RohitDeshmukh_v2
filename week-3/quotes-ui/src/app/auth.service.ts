import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, finalize, map, of, shareReplay, tap, throwError } from 'rxjs';

/** Exactly what POST /api/auth/login returns. */
interface LoginResponse {
  readonly access_token: string;
  readonly refresh_token: string;
  readonly expires_in: number;
}

interface Tokens {
  readonly access: string;
  readonly refresh: string;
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

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  // Also saved in sessionStorage: a reload keeps you logged in, and closing the tab forgets them.
  // The price: any script running on this page could read them.
  private readonly tokens = signal<Tokens | null>(savedTokens());
  readonly token = computed(() => this.tokens()?.access ?? null);
  readonly signedIn = computed(() => this.tokens() !== null);

  private refreshing: Observable<void> | null = null;

  login(email: string, password: string): Observable<void> {
    return this.http.post<LoginResponse>('/api/auth/login', { email, password }).pipe(
      tap((response) => this.save(response)),
      map(() => undefined),
    );
  }

  /**
   * Swap the refresh token for a new pair. A refresh token works only once: sending it twice makes the API
   * revoke the whole token family. So callers that come while a refresh is running share that one.
   */
  refresh(): Observable<void> {
    const sent = this.tokens()?.refresh;
    if (!sent) return throwError(() => new Error('Not signed in'));

    this.refreshing ??= this.http.post<LoginResponse>('/api/auth/refresh', { refresh_token: sent }).pipe(
      tap((response) => {
        if (this.tokens()?.refresh === sent) this.save(response); // not if the user logged out meanwhile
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
    const refresh = this.tokens()?.refresh;
    this.signOut();
    if (!refresh) return of(true);

    return this.http.post('/api/auth/logout', { refresh_token: refresh }).pipe(
      map(() => true),
      catchError(() => of(false)),
    );
  }

  private save(response: LoginResponse): void {
    const tokens = { access: response.access_token, refresh: response.refresh_token };
    this.tokens.set(tokens);
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(tokens));
  }
}
