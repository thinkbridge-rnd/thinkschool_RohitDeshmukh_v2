/** One quote exactly as GET /api/quotes returns it. */
export interface Quote {
  readonly id: number;
  readonly author: string;
  readonly text: string;
  readonly createdAt?: string;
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
