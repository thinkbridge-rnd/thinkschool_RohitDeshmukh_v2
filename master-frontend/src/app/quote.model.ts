/** One quote exactly as GET /api/quotes returns it. */
export interface Quote {
  readonly id: number;
  readonly author: string;
  readonly text: string;
  readonly createdAt?: string;
  // The two below come only with a single quote, not with the list.
  /** Who added it, null when unknown */
  readonly createdBy?: string | null;
  /** Did I add it? */
  readonly mine?: boolean;
}

/** The body of POST /api/quotes (QuoteInputRequest on the server). */
export type NewQuote = Pick<Quote, 'author' | 'text'>;

/** The server's limits (Quote.AuthorMaxLength / Quote.TextMaxLength), measured after trimming. */
export const AUTHOR_MAX_LENGTH = 200;
export const TEXT_MAX_LENGTH = 1000;

/** One page of the list. total is null when the API does not say how many quotes there are. */
export interface QuotePage {
  readonly quotes: readonly Quote[];
  readonly total: number | null;
}
