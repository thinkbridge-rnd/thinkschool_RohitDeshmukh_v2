import { Injectable, signal } from '@angular/core';

import { Quote } from '../quote.model';

/** Where you are in the list. It outlives the list page, so coming back from a quote does not jump to page 1. */
@Injectable({ providedIn: 'root' })
export class ListPosition {
  readonly page = signal(1);
  readonly size = signal(5);

  // The last page that loaded. A page being opened can draw it at once, while the fresh copy is on its way.
  // The View Transition needs that: it takes its "after" picture as soon as the new page is drawn.
  private last: { page: number; size: number; quotes: readonly Quote[] } = { page: 0, size: 0, quotes: [] };

  remember(page: number, size: number, quotes: readonly Quote[]): void {
    this.last = { page, size, quotes };
  }

  remembered(page: number, size: number): readonly Quote[] {
    return this.last.page === page && this.last.size === size ? this.last.quotes : [];
  }

  find(id: number): Quote | null {
    return this.last.quotes.find((quote) => quote.id === id) ?? null;
  }
}
