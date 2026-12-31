import { Component, ElementRef, Injector, afterNextRender, inject, input, output, signal, viewChild } from '@angular/core';

/** A button that asks "are you sure?" in its own place before it does anything. Used for every delete. */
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
    /* No box around it, so its words line up with the text above and below. */
    .start { margin-inline: calc(-1 * var(--space-100)); }
    .ask { display: flex; flex-wrap: wrap; align-items: center; gap: var(--space-100); font-size: 14px; line-height: 20px; }
    @media (max-width: 480px) { .ask span { flex-basis: 100%; } }
  `,
})
export class ConfirmButton {
  private readonly injector = inject(Injector);

  /** For example "Delete quote?". Also the name screen readers use for the first button. */
  readonly question = input.required<string>();
  /** The words on the first button. */
  readonly label = input('Delete');
  readonly confirmed = output<void>();

  protected readonly asking = signal(false);
  private readonly start = viewChild<ElementRef<HTMLButtonElement>>('start');
  private readonly yes = viewChild<ElementRef<HTMLButtonElement>>('yes');

  protected show(asking: boolean): void {
    this.asking.set(asking);
    // The clicked button has just been replaced, so move keyboard focus to the new one.
    afterNextRender(() => (this.yes() ?? this.start())?.nativeElement.focus(), { injector: this.injector });
  }

  protected confirm(): void {
    this.show(false);
    this.confirmed.emit();
  }
}
