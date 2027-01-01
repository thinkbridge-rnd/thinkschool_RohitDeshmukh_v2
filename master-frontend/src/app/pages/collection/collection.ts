import { Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';

import { AuthService } from '../../auth.service';
import { Collection } from '../../collection.model';
import { CollectionsService } from '../../collections.service';
import { ConfirmButton } from '../../confirm-button/confirm-button';
import { FailedAction } from '../../failed-action.service';
import { NoticeService } from '../../notice.service';
import { Quote } from '../../quote.model';

const NOT_YOURS = 'Only the owner of this collection can change it.';

/** /collections/:id : one collection and its quotes. No login needed to read. */
@Component({
  selector: 'app-collection-page',
  imports: [RouterLink, ConfirmButton],
  templateUrl: './collection.html',
  styleUrl: './collection.css',
})
export class CollectionPage implements OnInit {
  private readonly api = inject(CollectionsService);
  private readonly failed = inject(FailedAction);
  private readonly notice = inject(NoticeService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  /** From the URL */
  readonly id = input.required<string>();

  protected readonly collection = signal<Collection | null>(null);
  protected readonly quotes = signal<readonly Quote[]>([]);
  protected readonly error = signal('');

  ngOnInit(): void {
    // The name and the quotes are two calls. forkJoin waits for both.
    forkJoin([this.api.get(this.id()), this.api.getQuotes(this.id())])
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ([collection, quotes]) => {
          this.collection.set(collection);
          this.quotes.set(quotes);
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  protected remove(quoteId: number): void {
    this.error.set('');
    this.api
      .removeQuote(this.id(), quoteId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.quotes.update((quotes) => quotes.filter((quote) => quote.id !== quoteId));
          this.notice.show(`Quote ${quoteId} removed from the collection.`);
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  protected delete(): void {
    this.error.set('');
    this.api
      .delete(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.notice.show('Collection deleted.');
          void this.router.navigateByUrl('/collections');
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  private fail(error: unknown): void {
    this.error.set(this.failed.explain(error, NOT_YOURS));
  }
}
