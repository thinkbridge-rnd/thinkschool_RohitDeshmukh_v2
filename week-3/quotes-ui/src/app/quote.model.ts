/** One quote exactly as GET /api/quotes returns it. */
export interface Quote {
  readonly id: number;
  readonly author: string;
  readonly text: string;
}

/** The body of POST /api/quotes (QuoteInputRequest on the server). */
export type NewQuote = Pick<Quote, 'author' | 'text'>;

/** The server's limits (Quote.AuthorMaxLength / Quote.TextMaxLength), measured after trimming. */
export const AUTHOR_MAX_LENGTH = 200;
export const TEXT_MAX_LENGTH = 1000;
