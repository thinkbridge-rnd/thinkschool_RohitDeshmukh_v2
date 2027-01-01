import { Component, ElementRef, Injector, afterNextRender, inject, input, output, signal, viewChild } from '@angular/core';

/** Asks "are you sure?" first. Used for every delete. */
@Component({
  selector: 'app-confirm-button',
  template: `
    @if (asking()) {
      <div class="ask" role="group" [attr.aria-label]="question()">
        <span>{{ question() }}</span>
        <button #yes type="button" class="danger" (click)="confirm()">Yes, delete</button>
        <button type="button" class="quiet" (click)="show(false)">Cancel</button>
      </div>
    } @else {
      <button #start type="button" class="quiet start" [attr.aria-label]="question().replace('?', '')" (click)="show(true)">{{ label() }}</button>
    }
  `,
  styles: `
    :host { justify-self: start; }
    /* No box, so line the words up with the text around it */
    .start { margin-inline: calc(-1 * var(--space-100)); }
    .ask { display: flex; flex-wrap: wrap; align-items: center; gap: var(--space-100); font-size: 14px; line-height: 20px; }
    @media (max-width: 480px) { .ask span { flex-basis: 100%; } }
  `,
})
export class ConfirmButton {
  private readonly injector = inject(Injector);

  /** For example "Delete quote?" */
  readonly question = input.required<string>();
  readonly label = input('Delete');
  readonly confirmed = output<void>();

  protected readonly asking = signal(false);
  private readonly start = viewChild<ElementRef<HTMLButtonElement>>('start');
  private readonly yes = viewChild<ElementRef<HTMLButtonElement>>('yes');

  protected show(asking: boolean): void {
    this.asking.set(asking);
    // The clicked button is gone: move the focus to the new one.
    afterNextRender(() => (this.yes() ?? this.start())?.nativeElement.focus(), { injector: this.injector });
  }

  protected confirm(): void {
    this.show(false);
    this.confirmed.emit();
  }
}
