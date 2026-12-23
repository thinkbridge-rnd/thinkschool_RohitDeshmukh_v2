import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, map, of, tap } from 'rxjs';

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

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  // Kept in memory only: a reload logs you out, and no script can read them from storage later.
  private readonly tokens = signal<Tokens | null>(null);
  readonly token = computed(() => this.tokens()?.access ?? null);
  readonly signedIn = computed(() => this.tokens() !== null);

  login(email: string, password: string): Observable<void> {
    return this.http.post<LoginResponse>('/api/auth/login', { email, password }).pipe(
      tap((response) => this.tokens.set({ access: response.access_token, refresh: response.refresh_token })),
      map(() => undefined),
    );
  }

  /** Forget the tokens here without telling the server (used when the server has already refused them). */
  signOut(): void {
    this.tokens.set(null);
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
}
