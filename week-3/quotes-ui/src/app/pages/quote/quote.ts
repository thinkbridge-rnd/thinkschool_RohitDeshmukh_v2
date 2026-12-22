import { Component, ElementRef, afterNextRender, computed, input, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';

import { QuoteDetail } from '../../quote-detail/quote-detail';

/** /quotes/:id : one quote on its own page. */
@Component({
  selector: 'app-quote-page',
  imports: [QuoteDetail, RouterLink],
  template: `
    <main #main class="narrow page" tabindex="-1">
      @if (quoteId(); as id) {
        <app-quote-detail [id]="id" />
      } @else {
        <section class="card">
          <h1>Quote detail</h1>
          <p role="alert" class="error">This quote does not exist.</p>
        </section>
      }
      <a class="back" routerLink="/">Back to all quotes</a>
    </main>
  `,
  styles: `
    .page { display: grid; gap: var(--space-200); }
    .page:focus { outline: none; }
  `,
})
export class QuotePage {
  /** The :id part of the URL, bound by the router. Anyone can type anything there. */
  readonly id = input.required<string>();

  protected readonly quoteId = computed(() => (/^[1-9]\d*$/.test(this.id()) ? Number(this.id()) : null));

  private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');

  constructor() {
    // The "View" link that was clicked is gone; start keyboard and screen reader users at the top of this page.
    afterNextRender(() => this.main().nativeElement.focus());
  }
}
