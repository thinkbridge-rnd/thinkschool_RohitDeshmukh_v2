import { Component } from '@angular/core';

import { QuotesList } from '../../quotes-list/quotes-list';

@Component({
  selector: 'app-home-page',
  imports: [QuotesList],
  template: `
    <main class="narrow">
      <app-quotes-list />
    </main>
  `,
})
export class HomePage {}
