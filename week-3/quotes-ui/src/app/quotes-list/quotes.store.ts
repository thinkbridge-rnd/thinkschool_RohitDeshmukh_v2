import { Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, map, of, switchMap } from 'rxjs';

import { AppError } from '../http/app-error';
import { Quote } from '../quote.model';
import { QuotesService } from '../quotes.service';

interface ListState {
  readonly page: number;
  readonly size: number;
  readonly status: 'loading' | 'error' | 'loaded';
  readonly quotes: readonly Quote[];
  readonly error: string;
}

/**
 * The state of the quotes list. One private signal, read-only values made from it, and methods that change it.
 * Nothing outside this class can write the state. It lives as long as the app, so the page number and the
 * quotes are still here when you come back from a quote.
 */
@Injectable({ providedIn: 'root' })
export class QuotesStore {
  private readonly api = inject(QuotesService);
  private readonly state = signal<ListState>({ page: 1, size: 5, status: 'loading', quotes: [], error: '' });
  private readonly requests = new Subject<{ page: number; size: number }>();

  readonly page = computed(() => this.state().page);
  readonly size = computed(() => this.state().size);
  readonly status = computed(() => this.state().status);
  readonly quotes = computed(() => this.state().quotes);
  readonly error = computed(() => this.state().error);

  readonly count = computed(() => this.quotes().length);
  readonly longest = computed<Quote | null>(() =>
    this.quotes().reduce<Quote | null>((best, q) => (best === null || q.text.length > best.text.length ? q : best), null),
  );
  // GET /api/quotes returns a bare array with no total, so a full page means "there may be a next one".
  readonly hasNext = computed(() => this.count() === this.size());

  constructor() {
    this.requests
      .pipe(
        // switchMap cancels the older request, so a slow old answer can never overwrite a newer one.
        switchMap(({ page, size }) =>
          this.api.getQuotes(page, size).pipe(
            map((quotes) => ({ status: 'loaded' as const, quotes, error: '' })),
            catchError((error: unknown) =>
              of({
                status: 'error' as const,
                quotes: [],
                error: error instanceof AppError ? error.message : 'Something unexpected went wrong.',
              }),
            ),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((result) => this.state.update((state) => ({ ...state, ...result })));
  }

  /** Fetch a page. With no arguments: the current one again (opening the list, or "Try again"). */
  load(page = this.page(), size = this.size()): void {
    const samePage = page === this.page() && size === this.size();
    // The same page keeps its quotes on screen while the fresh copy loads. Another page must not show the old ones.
    this.state.update((state) => ({ page, size, status: 'loading', error: '', quotes: samePage ? state.quotes : [] }));
    this.requests.next({ page, size });
  }

  next(): void {
    this.load(this.page() + 1);
  }

  previous(): void {
    this.load(Math.max(1, this.page() - 1));
  }

  setSize(size: number): void {
    this.load(1, size); // a different page size makes the old page number meaningless
  }

  /** The quote with this id, if it is on the page we hold. */
  find(id: number): Quote | null {
    return this.quotes().find((quote) => quote.id === id) ?? null;
  }
}
