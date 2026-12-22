import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, Injector, afterNextRender, inject, output, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../auth.service';
import { fieldErrors } from '../problem';
import { AUTHOR_MAX_LENGTH, Quote, TEXT_MAX_LENGTH } from '../quote.model';
import { QuotesService } from '../quotes.service';
import { QuoteDraft } from './quote-draft.service';
import { maxTrimmedLength, requiredText } from './quote-validators';

type Field = 'author' | 'text';

const REQUIRED: Record<Field, string> = { author: "Enter the author's name.", text: 'Enter the quote text.' };
const LABEL: Record<Field, string> = { author: 'Author', text: 'Quote' };

@Component({
  selector: 'app-create-quote',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './create-quote.html',
})
export class CreateQuote {
  private readonly auth = inject(AuthService);
  private readonly draft = inject(QuoteDraft);
  private readonly quotesService = inject(QuotesService);
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);

  readonly created = output<Quote>();
  readonly sessionExpired = output<void>();

  private readonly authorField = viewChild<ElementRef<HTMLInputElement>>('authorField');
  private readonly textField = viewChild<ElementRef<HTMLTextAreaElement>>('textField');
  private readonly formAlert = viewChild.required<ElementRef<HTMLElement>>('formAlert');

  protected readonly authorMax = AUTHOR_MAX_LENGTH;
  protected readonly textMax = TEXT_MAX_LENGTH;

  protected readonly form = new FormGroup({
    author: new FormControl('', { nonNullable: true, validators: [requiredText, maxTrimmedLength(AUTHOR_MAX_LENGTH)] }),
    text: new FormControl('', { nonNullable: true, validators: [requiredText, maxTrimmedLength(TEXT_MAX_LENGTH)] }),
  });
  protected readonly submitting = signal(false);
  protected readonly failure = signal('');

  constructor() {
    const draft = this.draft.take();
    if (draft) this.form.setValue(draft);
    afterNextRender(() => this.authorField()?.nativeElement.focus());
  }

  protected showError(name: Field): boolean {
    const control = this.form.controls[name];
    return control.invalid && control.touched;
  }

  protected errorFor(name: Field): string {
    const errors = this.form.controls[name].errors;
    if (errors?.['required']) return REQUIRED[name];
    if (errors?.['maxLength']) {
      const { max, length } = errors['maxLength'] as { max: number; length: number };
      return `${LABEL[name]} must be ${max} characters or fewer (now ${length}).`;
    }
    return (errors?.['server'] as string | undefined) ?? '';
  }

  /** The hint is always read with the field; the error is added only while it exists, so no id points at nothing. */
  protected describedBy(name: Field): string {
    const hint = `quote-${name}-hint`;
    return this.showError(name) ? `${hint} quote-${name}-error` : hint;
  }

  protected submit(): void {
    if (this.submitting()) return;
    this.failure.set('');

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    this.submitting.set(true);
    const { author, text } = this.form.getRawValue();
    this.quotesService
      .createQuote({ author: author.trim(), text: text.trim() })
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (quote) => {
          this.form.reset();
          this.created.emit(quote);
        },
        error: (error: HttpErrorResponse) => this.handleFailure(error),
      });
  }

  private handleFailure(error: HttpErrorResponse): void {
    if (error.status === 400) {
      const errors = fieldErrors(error);
      let matched = false;
      for (const name of ['author', 'text'] as const) {
        if (errors[name]) {
          this.form.controls[name].setErrors({ server: errors[name] }); // cleared again when the user edits
          this.form.controls[name].markAsTouched();
          matched = true;
        }
      }
      if (matched) {
        this.focusFirstInvalid();
        return;
      }
    }

    if (error.status === 401) {
      this.draft.save(this.form.getRawValue());
      this.auth.signOut();
      this.sessionExpired.emit();
      return;
    }

    if (error.status === 403) {
      this.failure.set('Your account is not allowed to add quotes.');
    } else if (error.status === 0 || error.status >= 500) {
      // The server may have saved it before the answer was lost, so do not claim "not saved": a blind retry could
      // create a duplicate. Behind a proxy (ng serve, a gateway) a stopped API shows up as 500/502/504, not 0.
      this.failure.set(
        `Could not confirm that the quote was saved (${error.status === 0 ? 'no response' : `HTTP ${error.status}`}). ` +
          'The API may be down. Check the list before you try again.',
      );
    } else {
      this.failure.set(`The quote was not saved (HTTP ${error.status}).`);
    }
    afterNextRender(() => this.formAlert().nativeElement.focus(), { injector: this.injector });
  }

  /** After the next render, so the error text and aria-describedby already exist when the field is announced. */
  private focusFirstInvalid(): void {
    afterNextRender(
      () => {
        const field = this.form.controls.author.invalid ? this.authorField() : this.textField();
        field?.nativeElement.focus();
      },
      { injector: this.injector },
    );
  }
}
