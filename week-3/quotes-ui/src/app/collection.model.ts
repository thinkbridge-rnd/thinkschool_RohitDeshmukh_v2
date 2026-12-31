/** One collection, as the API returns it. */
export interface Collection {
  readonly id: string;
  readonly name: string;
  readonly items: readonly { readonly quoteId: number; readonly addedAt: string }[];
}

/** The same limits as the API. */
export const NAME_MIN_LENGTH = 3;
export const NAME_MAX_LENGTH = 80;
