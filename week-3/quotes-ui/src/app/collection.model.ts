/** One collection exactly as the API returns it (CollectionResponse on the server). */
export interface Collection {
  readonly id: string;
  readonly name: string;
  readonly items: readonly { readonly quoteId: number; readonly addedAt: string }[];
}

/** The server's limits (Collection.NameMinLength / NameMaxLength), measured after trimming. */
export const NAME_MIN_LENGTH = 3;
export const NAME_MAX_LENGTH = 80;
