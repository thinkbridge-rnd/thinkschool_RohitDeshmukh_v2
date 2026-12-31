import { Component, DestroyRef, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { Collection } from '../collection.model';
import { CollectionsService } from '../collections.service';
import { FailedAction } from '../failed-action.service';

/** A button that opens a list of your collections. Click one to add the quote. */
@Component({
  selector: 'app-add-to-collection',
  imports: [RouterLink],
  template: `
    <button #toggle type="button" class="toggle" [attr.aria-expanded]="open()" [attr.aria-label]="'Add to collection: quote ' + quoteId()"
      (click)="open() ? open.set(false) : show()">Add to collection</button>

    @if (open()) {
      <div class="panel">
        @if (collections(); as mine) {
          <ul>
            @for (collection of mine; track collection.id) {
              <li>
                <button type="button" [attr.aria-disabled]="has(collection)" (click)="add(collection)">
                  <span class="name">{{ collection.name }}</span>
                  @if (has(collection)) {
                    &ngsp;<span class="hint">Added</span>
                  }
                </button>
              </li>
            } @empty {
              <li class="hint">No collections yet. <a routerLink="/collections">Make a collection</a></li>
            }
          </ul>
        } @else if (!error()) {
          <p role="status" class="hint">Loading collections…</p>
        }
        <p role="status" class="spoken">{{ spoken() }}</p>
        <div role="alert">
          @if (error()) {
            <p class="error">{{ error() }}</p>
          }
        </div>
      </div>
    }
  `,
  styles: `
    /* Above the link that covers the card. An open list is also above the next cards. */
    :host { position: relative; z-index: 1; display: inline-block; }
    :host(.open) { z-index: 2; }
    .toggle::after {
      content: ''; display: inline-block; width: 6px; height: 6px; margin-left: var(--space-75);
      border: solid; border-width: 0 1.5px 1.5px 0; transform: translateY(-3px) rotate(45deg);
    }
    .panel {
      position: absolute; top: calc(100% + var(--space-50)); left: 0; width: 232px; max-height: 240px; overflow-y: auto;
      background: var(--color-surface); border: 1px solid var(--color-text); border-radius: var(--radius-control);
    }
    ul { list-style: none; margin: 0; padding: 0; }
    li + li { border-top: 1px solid var(--color-border); }
    li button { display: flex; justify-content: space-between; gap: var(--space-100); width: 100%; min-height: 44px; align-items: center; text-align: left; border: 0; }
    li button:hover, li button:focus-visible { background: var(--color-page); }
    li button:focus-visible { outline-offset: -2px; }
    li button[aria-disabled='true'] { opacity: 1; cursor: default; }
    .name { min-width: 0; overflow-wrap: anywhere; }
    p.hint, li.hint { padding: var(--space-100); }
    a { color: var(--color-text); }
    /* Only for screen readers */
    .spoken { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
  `,
  host: {
    '[class.open]': 'open()',
    '(document:click)': 'closeIfOutside($event)',
    '(document:focusin)': 'closeIfOutside($event)',
    '(keydown.escape)': 'closeWithKey()',
  },
})
export class AddToCollection {
  private readonly api = inject(CollectionsService);
  private readonly failed = inject(FailedAction);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly toggle = viewChild.required<ElementRef<HTMLButtonElement>>('toggle');

  readonly quoteId = input.required<number>();

  protected readonly open = signal(false);
  /** null = still loading */
  protected readonly collections = signal<readonly Collection[] | null>(null);
  protected readonly error = signal('');
  protected readonly spoken = signal('');
  private saving = false;

  /** Loads the collections only now, not once for every card. */
  protected show(): void {
    this.open.set(true);
    this.error.set('');
    this.spoken.set('');
    this.api
      .getMine()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (mine) => this.collections.set(mine), error: (error: unknown) => this.fail(error) });
  }

  protected has(collection: Collection): boolean {
    return collection.items.some((item) => item.quoteId === this.quoteId());
  }

  protected add(collection: Collection): void {
    if (this.saving || this.has(collection)) return;
    this.saving = true;
    this.error.set('');
    this.spoken.set('');
    this.api
      .addQuote(collection.id, this.quoteId())
      .pipe(
        finalize(() => (this.saving = false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (changed) => {
          this.collections.update((mine) => mine?.map((c) => (c.id === changed.id ? changed : c)) ?? null);
          this.spoken.set(`Quote ${this.quoteId()} added to ${changed.name}.`);
        },
        error: (error: unknown) => this.fail(error),
      });
  }

  protected closeIfOutside(event: Event): void {
    if (!this.host.nativeElement.contains(event.target as Node)) this.open.set(false);
  }

  protected closeWithKey(): void {
    this.open.set(false);
    this.toggle().nativeElement.focus();
  }

  private fail(error: unknown): void {
    this.error.set(this.failed.explain(error, 'Only the owner of this collection can change it.'));
  }
}
