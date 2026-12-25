import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import axe from 'axe-core';

import { apiInterceptors } from '../http/api-interceptors';
import { AuthService } from '../auth.service';
import { Quote } from '../quote.model';
import { CreateQuote } from './create-quote';
import { QuoteDraft } from './quote-draft.service';

describe('CreateQuote', () => {
  let fixture: ComponentFixture<CreateQuote>;
  let http: HttpTestingController;
  let el: HTMLElement;
  let created: Quote[];
  let expired: number;

  const author = () => el.querySelector<HTMLInputElement>('#quote-author')!;
  const text = () => el.querySelector<HTMLTextAreaElement>('#quote-text')!;
  const button = () => el.querySelector<HTMLButtonElement>('button[type=submit]')!;

  const type = async (field: HTMLInputElement | HTMLTextAreaElement, value: string) => {
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  };
  const submit = async () => {
    button().click();
    await fixture.whenStable();
  };
  const fill = async (a: string, t: string) => {
    await type(author(), a);
    await type(text(), t);
  };
  const open = async () => {
    fixture = TestBed.createComponent(CreateQuote);
    el = fixture.nativeElement as HTMLElement;
    fixture.componentInstance.created.subscribe((q) => created.push(q));
    fixture.componentInstance.sessionExpired.subscribe(() => expired++);
    await fixture.whenStable();
  };
  // jsdom has no layout, so axe cannot measure contrast here; that is checked in a real browser.
  const violations = async () =>
    (await axe.run(el, { rules: { 'color-contrast': { enabled: false }, region: { enabled: false } } })).violations.map((v) => v.id);

  beforeEach(async () => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      imports: [CreateQuote],
      providers: [provideZonelessChangeDetection(), provideHttpClient(withInterceptors(apiInterceptors)), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    // The page is only reachable when logged in (see the route guard).
    TestBed.inject(AuthService).login('ada@example.test', 'not-a-real-password').subscribe();
    http.expectOne('/api/auth/login').flush({ access_token: 'test-token', refresh_token: 'r', expires_in: 900 });
    created = [];
    expired = 0;
    await open();
  });

  afterEach(() => http.verify());

  it('starts with focus on the author field', () => {
    expect(document.activeElement).toBe(author());
  });

  it('empty submit: shows both errors, wires aria to them, focuses the first and sends nothing', async () => {
    await submit();

    for (const field of [author(), text()]) {
      expect(field.getAttribute('aria-invalid')).toBe('true');
      const ids = field.getAttribute('aria-describedby')!.split(' ');
      expect(ids.map((id) => el.querySelector(`#${id}`)?.textContent?.trim())).not.toContain(undefined);
      expect(ids).toContain(`${field.id}-error`);
    }
    expect(el.textContent).toContain("Enter the author's name.");
    expect(document.activeElement).toBe(author());
    http.expectNone('/api/quotes');
  });

  it('focuses the quote field when only the quote is wrong', async () => {
    await type(author(), 'Ada');
    await submit();
    expect(document.activeElement).toBe(text());
  });

  it('treats spaces only as blank, like the API does', async () => {
    await fill('   ', '\n\t ');
    await submit();
    expect(el.textContent).toContain('Enter the quote text.');
    http.expectNone('/api/quotes');
  });

  it('rejects 201 and 1001 characters', async () => {
    await fill('a'.repeat(201), 'b'.repeat(1001));
    await submit();
    expect(el.textContent).toContain('200 characters or fewer (now 201)');
    expect(el.textContent).toContain('1000 characters or fewer (now 1001)');
    http.expectNone('/api/quotes');
  });

  it('accepts exactly 200 and 1000 characters with padding, and sends them trimmed with the token', async () => {
    await fill(`  ${'a'.repeat(200)}  `, ` ${'b'.repeat(1000)} `);
    await submit();

    const request = http.expectOne('/api/quotes');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ author: 'a'.repeat(200), text: 'b'.repeat(1000) });
    expect(request.request.headers.get('Authorization')).toBe('Bearer test-token');
    request.flush({ id: 7, author: 'Ada', text: 'x' }, { status: 201, statusText: 'Created' });
  });

  it('while submitting: keeps focus on the button, locks the fields and ignores a second submit', async () => {
    await fill('Ada', 'Hello');
    button().focus();
    await submit();

    expect(button().getAttribute('aria-disabled')).toBe('true');
    expect(button().disabled).toBe(false);
    expect(document.activeElement).toBe(button());
    expect(author().readOnly).toBe(true);
    await submit();
    http.expectOne('/api/quotes').flush({ id: 7, author: 'Ada', text: 'Hello' }); // expectOne fails if there were two
  });

  it('success: clears the form without showing errors, and tells the page', async () => {
    await fill('Ada', 'Hello');
    await submit();
    http.expectOne('/api/quotes').flush({ id: 7, author: 'Ada', text: 'Hello' }, { status: 201, statusText: 'Created' });
    await fixture.whenStable();

    expect(author().value).toBe('');
    expect(author().getAttribute('aria-invalid')).toBe('false');
    expect(created.map((q) => q.id)).toEqual([7]);
  });

  it('400: puts the server message on its field, focuses it, and drops it once the user edits', async () => {
    await fill('Ada', 'Hello');
    await submit();
    http.expectOne('/api/quotes').flush({ errors: { Text: ['Text was refused.'] } }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();

    expect(el.querySelector('#quote-text-error')!.textContent!.trim()).toBe('Text was refused.');
    expect(document.activeElement).toBe(text());
    expect(text().value).toBe('Hello');

    await type(text(), 'Hello again');
    expect(el.querySelector('#quote-text-error')).toBeNull();
  });

  it('401: logs out, tells the page, and the text is back the next time the form opens', async () => {
    await fill('Ada', 'Hello');
    await submit();
    http.expectOne('/api/quotes').flush(null, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    expect(expired).toBe(1);
    expect(TestBed.inject(AuthService).signedIn()).toBe(false);

    await open(); // the user comes back from the login page
    expect(author().value).toBe('Ada');
    expect(text().value).toBe('Hello');
    expect(TestBed.inject(QuoteDraft).take()).toBeNull(); // handed out once only
  });

  it.each([
    [500, 'Could not confirm that the quote was saved (HTTP 500)'],
    [504, 'Could not confirm that the quote was saved (HTTP 504)'],
    [0, 'Could not confirm that the quote was saved (no response)'],
    [403, 'not allowed to add quotes'],
    [429, 'was not saved (HTTP 429)'],
  ])('HTTP %i: explains it and keeps the text', async (code, message) => {
    await fill('Ada', 'Hello');
    await submit();
    const request = http.expectOne('/api/quotes');
    if (code === 0) request.error(new ProgressEvent('error'));
    else request.flush(null, { status: code, statusText: 'x' });
    await fixture.whenStable();

    expect(el.textContent).toContain(message);
    expect(author().value).toBe('Ada');
  });

  it('has no axe violations when empty or showing errors', async () => {
    expect(await violations()).toEqual([]);
    await submit();
    expect(await violations()).toEqual([]);
  });
});
