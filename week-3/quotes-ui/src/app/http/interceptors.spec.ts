import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { AuthService } from '../auth.service';
import { apiInterceptors } from './api-interceptors';
import { AppError } from './app-error';

const fail = (status: number) => ({ status, statusText: 'x' });

describe('API interceptors', () => {
  let client: HttpClient;
  let http: HttpTestingController;
  let result: unknown;

  const get = (url = '/api/quotes') => client.get(url).subscribe({ next: (v) => (result = v), error: (e) => (result = e) });
  const post = (url = '/api/quotes') => client.post(url, {}).subscribe({ next: (v) => (result = v), error: (e) => (result = e) });

  function logIn(): void {
    TestBed.inject(AuthService).login('a@example.test', 'pw').subscribe();
    http.expectOne('/api/auth/login').flush({ access_token: 'token-1', refresh_token: 'r', expires_in: 900 });
  }

  beforeEach(() => {
    sessionStorage.clear();
    vi.useFakeTimers(); // so the test decides when the retry wait is over
    result = undefined;
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors(apiInterceptors)), provideHttpClientTesting()],
    });
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
  });

  describe('auth header', () => {
    it('is added to our API after login', () => {
      logIn();
      post();
      expect(http.expectOne('/api/quotes').request.headers.get('Authorization')).toBe('Bearer token-1');
    });

    it('is not added when logged out', () => {
      get();
      expect(http.expectOne('/api/quotes').request.headers.has('Authorization')).toBe(false);
    });

    it('is never sent to another site', () => {
      logIn();
      for (const url of ['https://example.com/api/quotes', '//example.com/api/quotes']) {
        get(url);
        expect(http.expectOne(url).request.headers.has('Authorization')).toBe(false);
      }
    });
  });

  describe('expired access token', () => {
    const newPair = { access_token: 'token-2', refresh_token: 'r2', expires_in: 900 };
    const token = (url = '/api/quotes') => {
      const call = http.expectOne(url);
      return { call, header: call.request.headers.get('Authorization') };
    };

    it('refreshes and sends the call again with the new token', () => {
      logIn();
      post();
      token().call.flush(null, fail(401));

      const refresh = http.expectOne('/api/auth/refresh');
      expect(refresh.request.body).toEqual({ refresh_token: 'r' });
      refresh.flush(newPair);

      const second = token();
      expect(second.header).toBe('Bearer token-2');
      second.call.flush({ id: 1 });
      expect(result).toEqual({ id: 1 });
    });

    it('two calls that fail together share one refresh', () => {
      logIn();
      post('/api/quotes');
      post('/api/collections');
      http.expectOne('/api/quotes').flush(null, fail(401));
      http.expectOne('/api/collections').flush(null, fail(401));

      http.expectOne('/api/auth/refresh').flush(newPair); // expectOne: exactly one

      expect(token('/api/quotes').header).toBe('Bearer token-2');
      expect(token('/api/collections').header).toBe('Bearer token-2');
    });

    it('gives the first 401 back when the refresh is refused', () => {
      logIn();
      post();
      http.expectOne('/api/quotes').flush(null, fail(401));
      http.expectOne('/api/auth/refresh').flush(null, fail(401));

      expect((result as AppError).status).toBe(401);
    });
  });

  describe('saved login', () => {
    it('survives a reload', () => {
      logIn();
      TestBed.resetTestingModule(); // like a reload: every service is created again
      TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });

      expect(TestBed.inject(AuthService).token()).toBe('token-1');
      http = TestBed.inject(HttpTestingController);
    });

    it('is removed by logout', () => {
      logIn();
      TestBed.inject(AuthService).logout().subscribe();
      http.expectOne('/api/auth/logout').flush(null);

      expect(sessionStorage.length).toBe(0);
    });
  });

  describe('retry', () => {
    it('retries a GET after 500 ms and then 1000 ms, then succeeds', () => {
      get();
      http.expectOne('/api/quotes').flush(null, fail(503));
      vi.advanceTimersByTime(499);
      http.expectNone('/api/quotes');
      vi.advanceTimersByTime(1);
      http.expectOne('/api/quotes').flush(null, fail(503));
      vi.advanceTimersByTime(999);
      http.expectNone('/api/quotes');
      vi.advanceTimersByTime(1);
      http.expectOne('/api/quotes').flush([]);

      expect(result).toEqual([]);
    });

    it('gives up after 3 attempts with one AppError', () => {
      get();
      for (const wait of [500, 1000, 0]) {
        http.expectOne('/api/quotes').flush(null, fail(500));
        vi.advanceTimersByTime(wait);
      }
      expect(result).toBeInstanceOf(AppError);
      expect((result as AppError).kind).toBe('server');
    });

    it('does not retry a 404', () => {
      get('/api/quotes/9');
      http.expectOne('/api/quotes/9').flush(null, fail(404));
      vi.advanceTimersByTime(5000);
      expect((result as AppError).kind).toBe('notFound');
    });

    it('does not retry a POST: that could create two quotes', () => {
      post();
      http.expectOne('/api/quotes').flush(null, fail(503));
      vi.advanceTimersByTime(5000);
      expect((result as AppError).kind).toBe('server');
    });

    it('stops retrying when the caller unsubscribes', () => {
      const subscription = get();
      http.expectOne('/api/quotes').flush(null, fail(503));
      subscription.unsubscribe();
      vi.advanceTimersByTime(5000);
      http.expectNone('/api/quotes');
    });
  });

  describe('typed error', () => {
    it('400 ValidationProblemDetails becomes field errors with lower-case names', () => {
      post();
      http.expectOne('/api/quotes').flush({ status: 400, errors: { Author: ['Author is required.'] } }, fail(400));

      const error = result as AppError;
      expect(error.kind).toBe('validation');
      expect(error.fieldErrors).toEqual({ author: 'Author is required.' });
      expect(error.message).toContain('not valid');
    });

    it('401 uses the ProblemDetails title', () => {
      post('/api/auth/login');
      http.expectOne('/api/auth/login').flush({ status: 401, title: 'Invalid email or password.' }, fail(401));
      expect((result as AppError).message).toBe('Invalid email or password.');
    });

    it('any other 4xx still gets a friendly message', () => {
      post();
      http.expectOne('/api/quotes').flush('<html>nope</html>', fail(415));
      expect((result as AppError).message).toBe('The request failed (HTTP 415).');
    });
  });
});
