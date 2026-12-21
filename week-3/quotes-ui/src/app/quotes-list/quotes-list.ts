import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { Quote } from '../quote.model';
import { QuotesService } from '../quotes.service';

/** The three things the list can be doing. A union means the template cannot show "loaded" data while "loading". */
type LoadState =
  | { readonly status: 'loading' }
  | { readonly status: 'error'; readonly message: string }
  | { readonly status: 'loaded'; readonly quotes: readonly Quote[] };

const LOADING: LoadState = { status: 'loading' };

function toErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    return error.status === 0
      ? 'Cannot reach the API. Check that it is running.'
      : `The API answered with an error (HTTP ${error.status}).`;
  }
  return 'Something unexpected went wrong.';
}

@Component({
  selector: 'app-quotes-list',
  templateUrl: './quotes-list.html',
  styleUrl: './quotes-list.css',
})
export class QuotesList {
  private readonly quotesService = inject(QuotesService);
  private readonly title = inject(Title);

  // ---- Talking to the parent: the list does not know about the detail panel, it only reports clicks ----------
  readonly selectedId = input<number | null>(null); // which quote the parent has open (to highlight it)
  readonly quoteSelected = output<number>(); // emitted with the quote id when "View" is clicked

  // ---- State: the only things the user can change -------------------------------------------------------------
  protected readonly page = signal(1);
  protected readonly size = signal(5);
  protected readonly sizes = [5, 10, 20] as const;
  private readonly attempt = signal(0); // bumped by "Try again" so the same page/size is fetched again

  // ---- Fetching: page/size/attempt -> request -> state. No effect() and no manual subscribe(). -----------------
  // switchMap cancels the previous HTTP call when a newer request arrives, so a slow old response can never
  // overwrite a newer one (the stale-response race).
  private readonly request = computed(() => ({
    page: this.page(),
    size: this.size(),
    attempt: this.attempt(),
  }));

  protected readonly state = toSignal(
    toObservable(this.request).pipe(
      switchMap(({ page, size }) =>
        this.quotesService.getQuotes(page, size).pipe(
          map((quotes): LoadState => ({ status: 'loaded', quotes })),
          catchError((error: unknown) => of<LoadState>({ status: 'error', message: toErrorMessage(error) })),
          startWith(LOADING),
        ),
      ),
    ),
    { initialValue: LOADING },
  );

  // ---- Derived values: computed() caches them and re-runs only when an input signal changes -------------------
  protected readonly quotes = computed(() => {
    const state = this.state();
    return state.status === 'loaded' ? state.quotes : [];
  });
  protected readonly errorMessage = computed(() => {
    const state = this.state();
    return state.status === 'error' ? state.message : '';
  });
  protected readonly count = computed(() => this.quotes().length);
  protected readonly longest = computed<Quote | null>(() =>
    this.quotes().reduce<Quote | null>((best, q) => (best === null || q.text.length > best.text.length ? q : best), null),
  );
  // The API returns a bare array (no total), so "last page" means "the page came back short".
  protected readonly hasNext = computed(() => this.count() === this.size());

  constructor() {
    // The one effect(): it pushes signal state OUT to the browser (the tab title), which is not part of the
    // signal graph. Anything that only derives a value from signals belongs in computed() instead.
    effect(() => {
      this.title.setTitle(`Quotes, page ${this.page()} (${this.count()} shown)`);
    });
  }

  protected previous(): void {
    this.page.update((p) => Math.max(1, p - 1));
  }

  protected next(): void {
    this.page.update((p) => p + 1);
  }

  protected setSize(value: string): void {
    this.size.set(Number(value));
    this.page.set(1); // a different page size makes the old page number meaningless
  }

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}
