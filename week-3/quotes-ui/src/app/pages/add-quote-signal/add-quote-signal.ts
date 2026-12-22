import { HttpErrorResponse } from '@angular/common/http';
import { Component, Injector, afterNextRender, inject, signal } from '@angular/core';
import { FormField, form, submit, validate } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { AuthService } from '../../auth.service';
import { QuoteDraft } from '../../create-quote/quote-draft.service';
import { NoticeService } from '../../notice.service';
import { fieldErrors } from '../../problem';
import { AUTHOR_MAX_LENGTH, TEXT_MAX_LENGTH } from '../../quote.model';
import { QuotesService } from '../../quotes.service';

/** One rule for both fields, the same as the API: trim first, then "not empty" and "not too long". */
function check(value: string, emptyMessage: string, max: number) {
  const length = value.trim().length;
  if (length === 0) return { kind: 'required', message: emptyMessage };
  if (length > max) return { kind: 'tooLong', message: `Use ${max} characters or fewer (now ${length}).` };
  return undefined;
}

/** The create-quote form again, this time with Signal Forms (preview). */
@Component({
  selector: 'app-add-quote-signal-page',
  imports: [FormField, RouterLink],
  templateUrl: './add-quote-signal.html',
})
export class AddQuoteSignalPage {
  private readonly quotesService = inject(QuotesService);
  private readonly auth = inject(AuthService);
  private readonly notice = inject(NoticeService);
  private readonly draft = inject(QuoteDraft);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);

  // The signal IS the form data. form() only adds state (touched, errors) on top of it.
  private readonly model = signal(this.draft.take() ?? { author: '', text: '' });

  // Not the built-in required() and maxLength(): required() accepts "   ", and maxLength() also sets the
  // maxlength attribute, so the browser silently cuts pasted text. The API does neither.
  protected readonly quoteForm = form(this.model, (path) => {
    validate(path.author, ({ value }) => check(value(), "Enter the author's name.", AUTHOR_MAX_LENGTH));
    validate(path.text, ({ value }) => check(value(), 'Enter the quote text.', TEXT_MAX_LENGTH));
  });

  protected readonly failure = signal('');

  constructor() {
    afterNextRender(() => this.quoteForm.author().focusBoundControl());
  }

  /** The message to show under a field, or '' while there is nothing to say. */
  protected errorOf(name: 'author' | 'text'): string {
    const field = this.quoteForm[name]();
    return field.touched() ? (field.errors()[0]?.message ?? '') : '';
  }

  protected async send(event: Event): Promise<void> {
    event.preventDefault(); // without this the browser reloads the page
    if (this.quoteForm().submitting()) return;
    this.failure.set('');

    // submit() marks every field touched and runs the action only when the form is valid.
    await submit(this.quoteForm, {
      action: async () => {
        const { author, text } = this.model();
        try {
          const quote = await firstValueFrom(this.quotesService.createQuote({ author: author.trim(), text: text.trim() }));
          this.notice.show(`Quote #${quote.id} by ${quote.author} added.`);
          await this.router.navigate(['/quotes', quote.id]);
          return undefined;
        } catch (error) {
          return this.handle(error as HttpErrorResponse);
        }
      },
    });
    this.focusFirstError();
  }

  /** Field errors go back to the form; anything else becomes one message above it. */
  private handle(error: HttpErrorResponse) {
    if (error.status === 401) {
      this.draft.save(this.model());
      this.auth.signOut();
      this.notice.show('Your login expired. Log in again; what you typed is kept.');
      void this.router.navigate(['/login'], { queryParams: { returnUrl: '/quotes/new-signal' } });
      return undefined;
    }

    const errors = error.status === 400 ? fieldErrors(error) : {};
    const onFields = (['author', 'text'] as const)
      .filter((name) => errors[name])
      .map((name) => ({ kind: 'server', message: errors[name], fieldTree: this.quoteForm[name] }));
    if (onFields.length > 0) return onFields; // Angular shows them on the field and clears them on the next edit

    this.failure.set(
      error.status === 0 || error.status >= 500
        ? 'Could not confirm that the quote was saved. Check the list before you try again.'
        : `The quote was not saved (HTTP ${error.status}).`,
    );
    return undefined;
  }

  private focusFirstError(): void {
    const first = (['author', 'text'] as const).find((name) => this.quoteForm[name]().invalid());
    if (first) {
      // After the render, so the error text is already on the page when the field is read out.
      afterNextRender(() => this.quoteForm[first]().focusBoundControl(), { injector: this.injector });
    }
  }
}
