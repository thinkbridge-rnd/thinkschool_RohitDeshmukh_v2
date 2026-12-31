import { Component, DestroyRef, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';

import { Collection } from '../collection.model';
import { CollectionsService } from '../collections.service';
import { FailedAction } from '../failed-action.service';
import { NoticeService } from '../notice.service';

/** On the quote page: choose one of your collections and put this quote in it. */
@Component({
  selector: 'app-add-to-collection',
  imports: [RouterLink],
  template: `
    @if (collections(); as mine) {
      @if (mine.length > 0) {
        <div class="row">
          <label for="collection-select">Collection</label>
          <select #choice id="collection-select">
            @for (collection of mine; track collection.id) {
              <option [value]="collection.id">{{ collection.name }}</option>
            }
          </select>
          <button type="button" (click)="add(choice.value)">Add to collection</button>
        </div>
      } @else {
        <p class="hint">To save this quote, <a routerLink="/collections">make a collection</a> first.</p>
      }
    }
    <div role="alert">
      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
    </div>
  `,
  styles: `
    .row { display: flex; flex-wrap: wrap; align-items: center; gap: var(--space-100); }
    label { font-size: 14px; line-height: 20px; font-weight: 600; }
    select { min-width: 0; max-width: 100%; text-overflow: ellipsis; }
    a { color: var(--color-text); }
    .error { margin-top: var(--space-100); }
  `,
})
export class AddToCollection {
  private readonly api = inject(CollectionsService);
  private readonly failed = inject(FailedAction);
  private readonly notice = inject(NoticeService);
  private readonly destroyRef = inject(DestroyRef);

  readonly quoteId = input.required<number>();

  protected readonly collections = signal<readonly Collection[] | null>(null);
  protected readonly error = signal('');

  constructor() {
    this.api
      .getMine()
      .pipe(takeUntilDestroyed())
      .subscribe({ next: (mine) => this.collections.set(mine), error: (error: unknown) => this.fail(error) });
  }

  protected add(collectionId: string): void {
    this.error.set('');
    this.api
      .addQuote(collectionId, this.quoteId())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (collection) => this.notice.show(`Quote ${this.quoteId()} added to ${collection.name}.`),
        error: (error: unknown) => this.fail(error),
      });
  }

  private fail(error: unknown): void {
    this.error.set(this.failed.explain(error, 'Only the owner of this collection can change it.'));
  }
}
