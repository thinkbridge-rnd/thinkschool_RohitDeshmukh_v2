import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { Quote } from '../quote.model';
import { QuotesService } from '../quotes.service';

/** Everything the detail panel can be showing. One union = it can never be "loading" and "loaded" at once. */
type DetailState =
  | { readonly status: 'idle' } // nothing chosen yet
  | { readonly status: 'loading' }
  | { readonly status: 'error'; readonly message: string }
  | { readonly status: 'loaded'; readonly quote: Quote };

const IDLE: DetailState = { status: 'idle' };
const LOADING: DetailState = { status: 'loading' };

function toErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 404) return 'This quote does not exist (it may have been deleted).';
    if (error.status === 0) return 'Cannot reach the API. Check that it is running.';
    return `The API answered with an error (HTTP ${error.status}).`;
  }
  return 'Something unexpected went wrong.';
}

@Component({
  selector: 'app-quote-detail',
  templateUrl: './quote-detail.html',
  styleUrl: './quote-detail.css',
})
export class QuoteDetail {
  private readonly quotesService = inject(QuotesService);

  /** The parent tells us which quote to show. null = nothing chosen. */
  readonly id = input<number | null>(null);

  // A signal only notifies when its value CHANGES. Clicking the same quote again would not refetch, so "Try again"
  // bumps this counter to force a new request for the same id.
  private readonly attempt = signal(0);
  private readonly request = computed(() => ({ id: this.id(), attempt: this.attempt() }));

  // id changes -> fetch that quote. switchMap cancels the previous request, so if the user clicks quote 2 and
  // then quickly quote 3, a late answer for quote 2 is thrown away and can never overwrite quote 3.
  protected readonly state = toSignal(
    toObservable(this.request).pipe(
      switchMap(({ id }) =>
        id === null
          ? of(IDLE)
          : this.quotesService.getQuote(id).pipe(
              map((quote): DetailState => ({ status: 'loaded', quote })),
              catchError((error: unknown) => of<DetailState>({ status: 'error', message: toErrorMessage(error) })),
              startWith(LOADING),
            ),
      ),
    ),
    { initialValue: IDLE },
  );

  protected readonly quote = computed(() => {
    const state = this.state();
    return state.status === 'loaded' ? state.quote : null;
  });
  protected readonly errorMessage = computed(() => {
    const state = this.state();
    return state.status === 'error' ? state.message : '';
  });

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}
