import { Injectable } from '@angular/core';

import { NewQuote } from '../quote.model';

/** Holds what was typed while the user goes to the login page and back (the form is destroyed on the way). */
@Injectable({ providedIn: 'root' })
export class QuoteDraft {
  private draft: NewQuote | null = null;

  save(quote: NewQuote): void {
    this.draft = quote;
  }

  /** Returns the saved text once, and forgets it. */
  take(): NewQuote | null {
    const draft = this.draft;
    this.draft = null;
    return draft;
  }
}
