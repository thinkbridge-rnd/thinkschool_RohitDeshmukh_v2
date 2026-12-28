import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';

import { apiInterceptors } from '../http/api-interceptors';
import { RETRY_DELAY_MS } from '../http/retry.interceptor';
import { failEveryAttempt } from '../http/testing';
import { Quote } from '../quote.model';
import { QuotesStore } from './quotes.store';

const quote = (id: number, text = `q${id}`): Quote => ({ id, author: 'Ada', text });
const fivePlusFrom = (start: number) => [0, 1, 2, 3, 4].map((i) => quote(start + i));

describe('QuotesStore', () => {
  let store: QuotesStore;
  let http: HttpTestingController;

  const request = (page: number, size = 5): TestRequest => http.expectOne(`/api/quotes?page=${page}&size=${size}`);

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors(apiInterceptors)),
        provideHttpClientTesting(),
        { provide: RETRY_DELAY_MS, useValue: 0 },
      ],
    });
    store = TestBed.inject(QuotesStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('asks nothing until load(), then goes loading -> loaded', () => {
    store.load();
    expect(store.status()).toBe('loading');

    request(1).flush([quote(1, 'short'), quote(2, 'a longer one')]);

    expect(store.status()).toBe('loaded');
    expect(store.count()).toBe(2);
    expect(store.totalPages()).toBeNull(); // no X-Total-Count header
    expect(store.hasNext()).toBe(false);
  });

  it('empty page: loaded with nothing', () => {
    store.load();
    request(1).flush([]);

    expect(store.status()).toBe('loaded');
    expect(store.count()).toBe(0);
  });

  it('error keeps the friendly message, and load() tries again', async () => {
    store.load();
    await failEveryAttempt(http, '/api/quotes?page=1&size=5', (r) => r.flush(null, { status: 500, statusText: 'x' }));

    expect(store.status()).toBe('error');
    expect(store.error()).toContain('HTTP 500');

    store.load();
    expect(store.error()).toBe('');
    request(1).flush([quote(1)]);
    expect(store.status()).toBe('loaded');
  });

  it('concurrent updates: Next twice before the answer keeps only the last page', () => {
    store.load();
    request(1).flush(fivePlusFrom(1));

    store.next();
    const page2 = request(2);
    store.next();

    expect(page2.cancelled).toBe(true);
    request(3).flush([quote(11)]);
    expect(store.page()).toBe(3);
    expect(store.quotes().map((q) => q.id)).toEqual([11]);
  });

  it('reloading the same page keeps its quotes; another page never shows the old ones', () => {
    store.load();
    request(1).flush(fivePlusFrom(1));

    store.load();
    expect(store.count()).toBe(5);
    request(1).flush(fivePlusFrom(1));

    store.next();
    expect(store.count()).toBe(0);
    request(2).flush([]);
  });

  it('counts the pages from the X-Total-Count header', () => {
    store.load();
    request(1).flush(fivePlusFrom(1), { headers: { 'X-Total-Count': '5' } });

    expect(store.totalPages()).toBe(1);
    expect(store.hasNext()).toBe(false); // a full page, but it is the only one
  });

  it('a new page size goes back to page 1', () => {
    store.load(3);
    request(3).flush([]);

    store.setSize(10);

    expect(store.page()).toBe(1);
    request(1, 10).flush([quote(1)]);
  });

  it('finds a quote on the page it holds', () => {
    store.load();
    request(1).flush([quote(4, 'four')]);

    expect(store.find(4)?.text).toBe('four');
    expect(store.find(9)).toBeNull();
  });
});
