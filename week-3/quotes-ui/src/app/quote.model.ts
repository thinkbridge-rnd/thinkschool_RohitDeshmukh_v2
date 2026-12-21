/** One quote exactly as GET /api/quotes returns it. */
export interface Quote {
  readonly id: number;
  readonly author: string;
  readonly text: string;
}
