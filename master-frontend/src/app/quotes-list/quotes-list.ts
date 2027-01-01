import { Component, effect, inject } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';

import { AddToCollection } from '../add-to-collection/add-to-collection';
import { AuthService } from '../auth.service';
import { QuotesStore } from './quotes.store';

/** The list page. It only shows the store and tells it what the user clicked. */
@Component({
  selector: 'app-quotes-list',
  imports: [RouterLink, AddToCollection],
  templateUrl: './quotes-list.html',
  styleUrl: './quotes-list.css',
})
export class QuotesList {
  protected readonly store = inject(QuotesStore);
  protected readonly auth = inject(AuthService);
  protected readonly sizes = [6, 12, 24] as const; // full rows of 2 or 3

  constructor() {
    // Fetch on every visit, so a quote added since the last one shows up.
    this.store.load();

    // The one effect(): it pushes signal state OUT to the browser (the tab title), which is not part of the
    // signal graph. Anything that only derives a value from signals belongs in computed() instead.
    const title = inject(Title);
    effect(() => title.setTitle(`Quotes, page ${this.store.page()} (${this.store.count()} shown)`));
  }

  protected jump(box: HTMLInputElement): void {
    this.store.goTo(box.valueAsNumber);
    box.value = String(this.store.page()); // show the page we really went to
  }

  protected setSize(value: string): void {
    this.store.setSize(Number(value));
  }
}
