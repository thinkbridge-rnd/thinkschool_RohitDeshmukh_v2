import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';

import { CreateQuote } from '../../create-quote/create-quote';
import { FormSwitch } from '../../form-switch/form-switch';
import { NoticeService } from '../../notice.service';
import { Quote } from '../../quote.model';

@Component({
  selector: 'app-add-quote-page',
  imports: [CreateQuote, FormSwitch],
  template: `
    <main class="narrow">
      <app-form-switch />
      <app-create-quote (created)="onCreated($event)" (sessionExpired)="onSessionExpired()" />
    </main>
  `,
})
export class AddQuotePage {
  private readonly router = inject(Router);
  private readonly notice = inject(NoticeService);

  protected onCreated(quote: Quote): void {
    this.notice.show(`Quote ${quote.id} by ${quote.author} added.`);
    void this.router.navigate(['/quotes', quote.id]);
  }

  protected onSessionExpired(): void {
    this.notice.show('Your login expired. Log in again; what you typed is kept.');
    void this.router.navigate(['/login'], { queryParams: { returnUrl: '/quotes/new' } });
  }
}
