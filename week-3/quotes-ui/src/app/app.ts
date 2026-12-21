import { Component, signal } from '@angular/core';

import { QuoteDetail } from './quote-detail/quote-detail';
import { QuotesList } from './quotes-list/quotes-list';

@Component({
  selector: 'app-root',
  imports: [QuotesList, QuoteDetail],
  template: `
    <main class="layout">
      <app-quotes-list [selectedId]="selectedId()" (quoteSelected)="selectedId.set($event)" />
      <app-quote-detail class="detail-column" [id]="selectedId()" />
    </main>
  `,
  styles: `
    /* Phone: one column, list first. Wide screens: list on the left, detail stays in view on the right. */
    .layout {
      display: grid;
      gap: var(--space-400);
      max-width: 960px;
      margin: 0 auto;
      padding: var(--space-400) var(--space-200) var(--space-600);
    }
    @media (min-width: 768px) {
      .layout { grid-template-columns: minmax(0, 1fr) 360px; align-items: start; }
      .detail-column { position: sticky; top: var(--space-400); }
    }
  `,
})
export class App {
  // The parent owns "which quote is open". The list reports clicks, the detail receives the id.
  protected readonly selectedId = signal<number | null>(null);
}
