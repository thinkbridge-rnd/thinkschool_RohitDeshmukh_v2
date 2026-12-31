import { Component, ElementRef, afterNextRender, computed, inject, input, viewChild } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

import { NoticeService } from '../../notice.service';
import { QuoteDetail } from '../../quote-detail/quote-detail';

/** /quotes/:id : one quote on its own page. */
@Component({
  selector: 'app-quote-page',
  imports: [QuoteDetail, RouterLink],
  template: `
    <main #main class="narrow page" tabindex="-1">
      @if (quoteId(); as id) {
        <app-quote-detail [id]="id" (deleted)="onDeleted(id)" />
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
    .page { display: grid; grid-template-columns: minmax(0, 1fr); gap: var(--space-200); }
    .page:focus { outline: none; }
  `,
})
export class QuotePage {
  /** The :id part of the URL, bound by the router. Anyone can type anything there. */
  readonly id = input.required<string>();

  protected readonly quoteId = computed(() => (/^[1-9]\d*$/.test(this.id()) ? Number(this.id()) : null));

  private readonly notice = inject(NoticeService);
  private readonly router = inject(Router);
  private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');

  constructor() {
    // The "View" link that was clicked is gone; start keyboard and screen reader users at the top of this page.
    afterNextRender(() => this.main().nativeElement.focus());
  }

  protected onDeleted(id: number): void {
    this.notice.show(`Quote ${id} deleted.`);
    void this.router.navigateByUrl('/');
  }
}
