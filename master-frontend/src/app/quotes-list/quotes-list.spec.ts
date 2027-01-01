import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';

import { apiInterceptors } from '../http/api-interceptors';
import { failEveryAttempt } from '../http/testing';
import { RETRY_DELAY_MS } from '../http/retry.interceptor';
import { Quote } from '../quote.model';
import { QuotesList } from './quotes-list';

const quote = (id: number, text: string, author = 'Ada'): Quote => ({ id, author, text });

describe('QuotesList', () => {
  let fixture: ComponentFixture<QuotesList>;
  let http: HttpTestingController;
  let el: HTMLElement;

  const text = () => el.textContent ?? '';
  const click = async (label: string) => {
    const button = [...el.querySelectorAll('button')].find((b) => b.textContent?.trim() === label);
    button?.click();
    await fixture.whenStable();
  };
  const pageBox = () => el.querySelector('input[type="number"]') as HTMLInputElement;
  const typePage = async (value: string) => {
    pageBox().value = value;
    pageBox().dispatchEvent(new Event('change'));
    await fixture.whenStable();
  };
  /** The one in-flight GET /api/quotes with these query params. */
  const expectRequest = (page: number, size: number): TestRequest =>
    http.expectOne((r) => r.url === '/api/quotes' && r.params.get('page') === `${page}` && r.params.get('size') === `${size}`);

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [QuotesList],
      providers: [provideZonelessChangeDetection(), provideHttpClient(withInterceptors(apiInterceptors)), provideHttpClientTesting(), { provide: RETRY_DELAY_MS, useValue: 0 }, provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(QuotesList);
    el = fixture.nativeElement as HTMLElement;
    await fixture.whenStable(); // first render + the toObservable hop that fires the first request
  });

  afterEach(() => http.verify());

  it('shows the loading state until the API answers', () => {
    expect(text()).toContain('Loading quotes');
    expectRequest(1, 6); // answered nothing yet
  });

  it('renders each quote with its number and a plain View button', async () => {
    expectRequest(1, 6).flush([quote(1, 'short'), quote(2, 'longer', 'Grace')]);
    await fixture.whenStable();

    expect(el.querySelectorAll('li').length).toBe(2);
    expect([...el.querySelectorAll('.number')].map((n) => n.textContent)).toEqual(['1', '2']);
    expect(el.querySelector('li a')?.textContent?.trim()).toBe('View');
    expect(text()).not.toContain('#');
    expect(text()).not.toContain('Loading quotes');
  });

  it('shows the total pages and jumps to the typed page, staying inside the range', async () => {
    const total = { headers: { 'X-Total-Count': '14' } };
    expectRequest(1, 6).flush([quote(1, 'a')], total);
    await fixture.whenStable();
    expect(el.querySelector('[data-testid="total-pages"]')?.textContent).toBe('of 3');

    await typePage('3');
    expectRequest(3, 6).flush([quote(13, 'last page')], total);
    await fixture.whenStable();
    expect([...el.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Next')?.disabled).toBe(true);

    await typePage(''); // an empty box changes nothing
    expect(pageBox().value).toBe('3');

    await typePage('0');
    expectRequest(1, 6).flush([quote(1, 'a')], total);
    await typePage('99');
    expect(pageBox().value).toBe('3');
    expectRequest(3, 6).flush([quote(13, 'last page')], total);
  });

  it('shows the empty state for an empty list', async () => {
    expectRequest(1, 6).flush([]);
    await fixture.whenStable();

    expect(text()).toContain('No quotes on this page.');
    expect(el.querySelectorAll('li').length).toBe(0);
    expect([...el.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Next')?.disabled).toBe(true);
  });

  it('shows an error with a retry button, and retry fetches again', async () => {
    await failEveryAttempt(http, '/api/quotes?page=1&size=6', (r) => r.flush(null, { status: 500, statusText: 'Server Error' }));
    await fixture.whenStable();
    expect(el.querySelector('[role="alert"]')?.textContent).toContain('HTTP 500');

    await click('Try again');
    expectRequest(1, 6).flush([quote(1, 'back again')]);
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')).toBeNull();
    expect(text()).toContain('back again');
  });

  it('says it cannot reach the API when the network fails', async () => {
    await failEveryAttempt(http, '/api/quotes?page=1&size=6', (r) => r.error(new ProgressEvent('error'), { status: 0 }));
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Cannot reach the API');
  });

  it('requests the next page, and Previous is disabled on page 1', async () => {
    expectRequest(1, 6).flush(Array.from({ length: 6 }, (_, i) => quote(i + 1, `q${i}`)));
    await fixture.whenStable();
    const previous = () => [...el.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Previous');
    expect(previous()?.disabled).toBe(true);

    await click('Next');
    expectRequest(2, 6).flush([quote(7, 'page two')]);
    await fixture.whenStable();

    expect(pageBox().value).toBe('2');
    expect(text()).toContain('page two');
    expect(previous()?.disabled).toBe(false);
  });

  it('changing the page size goes back to page 1', async () => {
    expectRequest(1, 6).flush(Array.from({ length: 6 }, (_, i) => quote(i + 1, `q${i}`)));
    await fixture.whenStable();
    await click('Next');
    expectRequest(2, 6).flush([quote(7, 'x')]);
    await fixture.whenStable();

    const select = el.querySelector('select') as HTMLSelectElement;
    select.value = '12';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expectRequest(1, 12).flush([quote(1, 'twelve per page')]);
    await fixture.whenStable();
    expect(pageBox().value).toBe('1');
  });

  it('cancels the old request when a newer one starts, so a stale response cannot win', async () => {
    expectRequest(1, 6).flush(Array.from({ length: 6 }, (_, i) => quote(i + 1, `q${i}`)));
    await fixture.whenStable();

    await click('Next'); // the page 2 request is in flight and has not answered yet...
    const slowPage2 = expectRequest(2, 6);
    expect([...el.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Next')?.disabled).toBe(true);

    const select = el.querySelector('select') as HTMLSelectElement; // ...and the user changes the page size
    select.value = '12';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    const newest = expectRequest(1, 12);

    expect(slowPage2.cancelled).toBe(true);
    newest.flush([quote(21, 'the newest answer')]);
    await fixture.whenStable();
    expect(text()).toContain('the newest answer');
    expect(pageBox().value).toBe('1');
  });

  it('keeps the browser tab title in sync (the one effect)', async () => {
    expectRequest(1, 6).flush([quote(1, 'a'), quote(2, 'b')]);
    await fixture.whenStable();

    expect(TestBed.inject(Title).getTitle()).toBe('Quotes, page 1 (2 shown)');
  });

  it('coming back shows the last page at once, then refreshes it', async () => {
    expectRequest(1, 6).flush([quote(1, 'seen before')]);
    await fixture.whenStable();

    const again = TestBed.createComponent(QuotesList);
    await again.whenStable();
    expect((again.nativeElement as HTMLElement).textContent).toContain('seen before');

    expectRequest(1, 6).flush([quote(1, 'updated')]);
    await again.whenStable();
    expect((again.nativeElement as HTMLElement).textContent).toContain('updated');
  });
});
