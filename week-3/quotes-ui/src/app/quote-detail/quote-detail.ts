import { DatePipe } from '@angular/common';
import { Component, computed, inject, input, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { AppError } from '../http/app-error';
import { Quote } from '../quote.model';
import { QuotesService } from '../quotes.service';
import { QuotesStore } from '../quotes-list/quotes.store';

/** Everything the detail view can be showing. One union = it can never be "loading" and "loaded" at once. */
type DetailState =
  | { readonly status: 'loading' }
  | { readonly status: 'error'; readonly message: string }
  | { readonly status: 'loaded'; readonly quote: Quote };

const LOADING: DetailState = { status: 'loading' };

function toErrorMessage(error: unknown): string {
  if (!(error instanceof AppError)) return 'Something unexpected went wrong.';
  return error.kind === 'notFound' ? 'This quote does not exist (it may have been deleted).' : error.message;
}

@Component({
  selector: 'app-quote-detail',
  imports: [DatePipe],
  templateUrl: './quote-detail.html',
  styleUrl: './quote-detail.css',
})
export class QuoteDetail {
  private readonly quotesService = inject(QuotesService);
  private readonly list = inject(QuotesStore);

  /** Which quote to show. */
  readonly id = input.required<number>();

  // A signal only notifies when its value CHANGES. Clicking the same quote again would not refetch, so "Try again"
  // bumps this counter to force a new request for the same id.
  private readonly attempt = signal(0);
  private readonly request = computed(() => ({ id: this.id(), attempt: this.attempt() }));

  // id changes -> fetch that quote. switchMap cancels the previous request, so if the user clicks quote 2 and
  // then quickly quote 3, a late answer for quote 2 is thrown away and can never overwrite quote 3.
  protected readonly state = toSignal(
    toObservable(this.request).pipe(
      switchMap(({ id }) =>
        this.quotesService.getQuote(id).pipe(
          map((quote): DetailState => ({ status: 'loaded', quote })),
          catchError((error: unknown) => of<DetailState>({ status: 'error', message: toErrorMessage(error) })),
          startWith(LOADING),
        ),
      ),
    ),
    { initialValue: LOADING },
  );

  /** While loading, the copy the list already has (if any). The answer from the API then replaces it. */
  protected readonly quote = computed(() => {
    const state = this.state();
    if (state.status === 'loaded') return state.quote;
    return state.status === 'loading' ? this.list.find(this.id()) : null;
  });
  protected readonly errorMessage = computed(() => {
    const state = this.state();
    return state.status === 'error' ? state.message : '';
  });

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }
}
