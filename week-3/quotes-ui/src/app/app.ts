import { Component } from '@angular/core';

import { QuotesList } from './quotes-list/quotes-list';

@Component({
  selector: 'app-root',
  imports: [QuotesList],
  template: '<main><app-quotes-list /></main>',
})
export class App {}
