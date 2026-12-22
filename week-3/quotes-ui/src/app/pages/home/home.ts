import { Component } from '@angular/core';

import { QuotesList } from '../../quotes-list/quotes-list';

@Component({
  selector: 'app-home-page',
  imports: [QuotesList],
  template: `
    <main class="home">
      <app-quotes-list />
    </main>
  `,
  styles: `
    .home { max-width: 640px; margin: 0 auto; padding: var(--space-300) var(--space-200) var(--space-600); }
  `,
})
export class HomePage {}
