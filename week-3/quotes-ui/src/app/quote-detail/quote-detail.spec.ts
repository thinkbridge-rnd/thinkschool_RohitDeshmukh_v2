import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { apiInterceptors } from '../http/api-interceptors';
import { failEveryAttempt } from '../http/testing';
import { QuotesStore } from '../quotes-list/quotes.store';
import { RETRY_DELAY_MS } from '../http/retry.interceptor';
import { Quote } from '../quote.model';
import { QuoteDetail } from './quote-detail';

const quote = (id: number, text: string, author = 'Ada'): Quote => ({ id, author, text });

describe('QuoteDetail', () => {
  let fixture: ComponentFixture<QuoteDetail>;
  let http: HttpTestingController;
  let el: HTMLElement;

  const text = () => el.textContent ?? '';
  /** Give the component a quote id, then let Angular react. */
  const choose = async (id: number) => {
    fixture.componentRef.setInput('id', id);
    await fixture.whenStable();
  };

  /** The list was open before: the store holds its page. */
  const listHolds = (quotes: Quote[]) => {
    TestBed.inject(QuotesStore).load();
    http.expectOne((r) => r.url === '/api/quotes').flush(quotes);
  };

  beforeEach(async () => {
    TestBed.configureTestingModule({
      imports: [QuoteDetail],
      providers: [provideZonelessChangeDetection(), provideHttpClient(withInterceptors(apiInterceptors)), provideHttpClientTesting(), { provide: RETRY_DELAY_MS, useValue: 0 }],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(QuoteDetail);
    el = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => http.verify());

  it('shows loading, then the quote', async () => {
    await choose(2);
    expect(el.querySelector('[role="status"]')?.textContent).toContain('Loading');

    http.expectOne('/api/quotes/2').flush(quote(2, 'Memory of the living.', 'Cicero'));
    await fixture.whenStable();

    expect(text()).toContain('Memory of the living.');
    expect(text()).toContain('Cicero');
    expect(el.querySelector('[role="status"]')).toBeNull();
  });

  it('shows a clear message for 404 (quote does not exist)', async () => {
    await choose(9999);
    http.expectOne('/api/quotes/9999').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('does not exist');
  });

  it('shows an error for a 500', async () => {
    await choose(1);
    await failEveryAttempt(http, '/api/quotes/1', (r) => r.flush(null, { status: 500, statusText: 'Server Error' }));
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('HTTP 500');
  });

  it('"Try again" refetches the same quote after an error', async () => {
    await choose(3);
    await failEveryAttempt(http, '/api/quotes/3', (r) => r.flush(null, { status: 500, statusText: 'Server Error' }));
    await fixture.whenStable();

    [...el.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Try again')?.click();
    await fixture.whenStable();
    http.expectOne('/api/quotes/3').flush(quote(3, 'Second time lucky.'));
    await fixture.whenStable();

    expect(text()).toContain('Second time lucky.');
  });

  it('shows an error when the API cannot be reached', async () => {
    await choose(1);
    await failEveryAttempt(http, '/api/quotes/1', (r) => r.error(new ProgressEvent('error'), { status: 0 }));
    await fixture.whenStable();

    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Cannot reach the API');
  });

  it('stale-response race: choosing quote 3 cancels the request for quote 2', async () => {
    await choose(2);
    const slow = http.expectOne('/api/quotes/2'); // never answered yet

    await choose(3);
    expect(slow.cancelled).toBe(true); // switchMap unsubscribed from the old request
    http.expectOne('/api/quotes/3').flush(quote(3, 'Newest choice.'));
    await fixture.whenStable();

    expect(text()).toContain('Newest choice.');
  });

  it('shows the copy the list already has while loading, then the fresh one', async () => {
    listHolds([quote(2, 'Old copy.', 'Cicero')]);
    await choose(2);
    expect(text()).toContain('Old copy.'); // on screen at once: the View Transition has something to move to

    http.expectOne('/api/quotes/2').flush(quote(2, 'Fresh copy.'));
    await fixture.whenStable();
    expect(text()).toContain('Fresh copy.');
  });

  it('drops the remembered copy when the API says the quote is gone', async () => {
    listHolds([quote(2, 'Old copy.', 'Cicero')]);
    await choose(2);
    http.expectOne('/api/quotes/2').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(text()).not.toContain('Old copy.');
    expect(text()).toContain('does not exist');
  });

  it('shows the date the quote was created', async () => {
    fixture.componentRef.setInput('id', 3);
    await fixture.whenStable();
    http.expectOne('/api/quotes/3').flush({ ...quote(3, 'dated'), createdAt: '2026-12-25T10:00:00' });
    await fixture.whenStable();

    expect(text()).toContain('Created on 25 Dec 2026');
    expect(text()).toContain('Quote 3');
    expect(text()).not.toContain('#');
  });
});
