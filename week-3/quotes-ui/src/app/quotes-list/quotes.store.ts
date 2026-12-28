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
  readonly total: number | null;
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
  private readonly state = signal<ListState>({ page: 1, size: 5, status: 'loading', quotes: [], total: null, error: '' });
  private readonly requests = new Subject<{ page: number; size: number }>();

  readonly page = computed(() => this.state().page);
  readonly size = computed(() => this.state().size);
  readonly status = computed(() => this.state().status);
  readonly quotes = computed(() => this.state().quotes);
  readonly error = computed(() => this.state().error);

  readonly count = computed(() => this.quotes().length);
  readonly totalPages = computed(() => {
    const total = this.state().total;
    return total === null ? null : Math.max(1, Math.ceil(total / this.size()));
  });
  // Without a total, a full page means "there may be a next one".
  readonly hasNext = computed(() => {
    const last = this.totalPages();
    return last === null ? this.count() === this.size() : this.page() < last;
  });

  constructor() {
    this.requests
      .pipe(
        // switchMap cancels the older request, so a slow old answer can never overwrite a newer one.
        switchMap(({ page, size }) =>
          this.api.getQuotes(page, size).pipe(
            map(({ quotes, total }) => ({ status: 'loaded' as const, quotes, total, error: '' })),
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
    this.state.update((state) => ({ ...state, page, size, status: 'loading', error: '', quotes: samePage ? state.quotes : [] }));
    this.requests.next({ page, size });
  }

  next(): void {
    this.load(this.page() + 1);
  }

  previous(): void {
    this.load(Math.max(1, this.page() - 1));
  }

  /** Jump to a page. A number that is too small or too big goes to the first or last page. */
  goTo(page: number): void {
    if (!Number.isInteger(page)) return; // an empty box
    this.load(Math.min(Math.max(1, page), this.totalPages() ?? page));
  }

  setSize(size: number): void {
    this.load(1, size); // a different page size makes the old page number meaningless
  }

  /** The quote with this id, if it is on the page we hold. */
  find(id: number): Quote | null {
    return this.quotes().find((quote) => quote.id === id) ?? null;
  }
}
