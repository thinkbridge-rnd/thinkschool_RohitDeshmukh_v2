import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import axe from 'axe-core';

import { apiInterceptors } from '../../http/api-interceptors';
import { AuthService } from '../../auth.service';
import { AddQuoteSignalPage } from './add-quote-signal';

describe('AddQuoteSignalPage (Signal Forms)', () => {
  let fixture: ComponentFixture<AddQuoteSignalPage>;
  let http: HttpTestingController;
  let el: HTMLElement;

  const settle = () => fixture.whenStable();
  const author = () => el.querySelector<HTMLInputElement>('#signal-author')!;
  const text = () => el.querySelector<HTMLTextAreaElement>('#signal-text')!;
  const button = () => el.querySelector<HTMLButtonElement>('button[type=submit]')!;
  const type = async (field: HTMLInputElement | HTMLTextAreaElement, value: string) => {
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await settle();
  };
  // submit() is a promise, so give it one turn of the event loop before looking.
  const submit = async () => {
    button().click();
    await new Promise((done) => setTimeout(done));
    await settle();
  };
  const fill = async (a: string, t: string) => {
    await type(author(), a);
    await type(text(), t);
  };
  const violations = async () =>
    (await axe.run(el, { rules: { 'color-contrast': { enabled: false }, region: { enabled: false } } })).violations.map((v) => v.id);

  beforeEach(async () => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      imports: [AddQuoteSignalPage],
      providers: [provideZonelessChangeDetection(), provideHttpClient(withInterceptors(apiInterceptors)), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(AuthService).login('ada@example.test', 'not-a-real-password').subscribe();
    http.expectOne('/api/auth/login').flush({ access_token: 't', refresh_token: 'r', expires_in: 900 });
    fixture = TestBed.createComponent(AddQuoteSignalPage);
    el = fixture.nativeElement as HTMLElement;
    await settle();
  });

  afterEach(() => http.verify());

  it('shows no errors before the user does anything', () => {
    expect(el.querySelector('.field-error')).toBeNull();
    expect(author().getAttribute('aria-invalid')).toBe('false');
    expect(document.activeElement).toBe(author());
  });

  it('is pristine at first and dirty after typing', async () => {
    const state = () => fixture.componentInstance['quoteForm'].author();
    expect(state().dirty()).toBe(false);
    expect(state().touched()).toBe(false);
    await type(author(), 'Ada');
    expect(state().dirty()).toBe(true);
  });

  it('shows an error once a field was touched and left empty', async () => {
    author().dispatchEvent(new Event('blur'));
    await settle();
    expect(el.textContent).toContain("Enter the author's name.");
    expect(el.textContent).not.toContain('Enter the quote text.');
  });

  it('empty submit: both errors, focus on the first field, nothing sent', async () => {
    await submit();
    expect(el.textContent).toContain("Enter the author's name.");
    expect(el.textContent).toContain('Enter the quote text.');
    expect(author().getAttribute('aria-describedby')).toBe('signal-author-error');
    expect(document.activeElement).toBe(author());
    http.expectNone('/api/quotes');
  });

  it('spaces only and too long text are not sent', async () => {
    await fill('   ', 'b'.repeat(1001));
    await submit();
    expect(el.textContent).toContain("Enter the author's name.");
    expect(el.textContent).toContain('now 1001');
    expect(author().hasAttribute('maxlength')).toBe(false);
    http.expectNone('/api/quotes');
  });

  it('sends trimmed values once, even if the button is clicked twice, then opens the new quote', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await fill('  Ada  ', ' Hello ');
    await submit();
    expect(button().getAttribute('aria-disabled')).toBe('true');
    await submit();

    const request = http.expectOne('/api/quotes'); // fails if there were two
    expect(request.request.body).toEqual({ author: 'Ada', text: 'Hello' });
    request.flush({ id: 7, author: 'Ada', text: 'Hello' }, { status: 201, statusText: 'Created' });
    await new Promise((done) => setTimeout(done));
    expect(navigate).toHaveBeenCalledWith(['/quotes', 7]);
  });

  it('400: the server message shows on its field and goes away when the user edits', async () => {
    await fill('Ada', 'Hello');
    await submit();
    http.expectOne('/api/quotes').flush({ errors: { Text: ['Text was refused.'] } }, { status: 400, statusText: 'Bad Request' });
    await new Promise((done) => setTimeout(done));
    await settle();

    expect(el.querySelector('#signal-text-error')!.textContent!.trim()).toBe('Text was refused.');
    expect(document.activeElement).toBe(text());
    await type(text(), 'Hello again');
    expect(el.querySelector('#signal-text-error')).toBeNull();
  });

  it('500: says it could not confirm, and keeps the text', async () => {
    await fill('Ada', 'Hello');
    await submit();
    http.expectOne('/api/quotes').flush(null, { status: 500, statusText: 'x' });
    await new Promise((done) => setTimeout(done));
    await settle();
    expect(el.textContent).toContain('Could not confirm');
    expect(text().value).toBe('Hello');
  });

  it('has no axe violations, empty or with errors', async () => {
    expect(await violations()).toEqual([]);
    await submit();
    expect(await violations()).toEqual([]);
  });
});
