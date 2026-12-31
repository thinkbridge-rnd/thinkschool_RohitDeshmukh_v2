import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import axe from 'axe-core';

import { App } from './app';
import { routes } from './app.routes';
import { AuthService } from './auth.service';
import { apiInterceptors } from './http/api-interceptors';
import { RETRY_DELAY_MS } from './http/retry.interceptor';

const seneca = { id: 7, author: 'Seneca', text: 'Luck is preparation.' };
const work = { id: 'c-1', name: 'Work', items: [{ quoteId: 7, addedAt: '2026-12-30T10:00:00Z' }] };

/** The whole app with a fake API: delete a quote, and everything with collections. */
describe('App: delete a quote, and collections', () => {
  let fixture: ComponentFixture<App>;
  let http: HttpTestingController;
  let router: Router;
  let el: HTMLElement;

  const settle = () => fixture.whenStable();
  const go = async (url: string) => {
    await router.navigateByUrl(url);
    await settle();
  };
  /** By visible text, or by the name screen readers use. */
  const button = (label: string) =>
    [...el.querySelectorAll<HTMLElement>('main a, main button')].find((e) => [e.textContent!.trim(), e.getAttribute('aria-label')].includes(label));
  const click = async (label: string) => {
    expect(button(label), `a link or button "${label}"`).toBeDefined();
    button(label)!.click();
    await settle();
  };
  const answer = async (method: string, url: string, body: unknown, status = 200) => {
    const request = http.expectOne((r) => r.method === method && r.url === url);
    request.flush(body as object, { status, statusText: 'x' });
    await settle();
    return request.request;
  };
  const notice = () => el.querySelector('[role=status].notice')!.textContent!.trim();
  const alerts = () => [...el.querySelectorAll('[role=alert]')].map((e) => e.textContent!.trim()).join('');
  const violations = async () => (await axe.run(el, { rules: { 'color-contrast': { enabled: false } } })).violations.map((v) => v.id);

  const openQuote = async (mine: unknown[] = [work]) => {
    await go('/quotes/7');
    await answer('GET', '/api/quotes/7', seneca);
    await answer('GET', '/api/collections', mine);
  };
  const openCollection = async () => {
    await go('/collections/c-1');
    http.expectOne('/api/collections/c-1').flush(work);
    http.expectOne('/api/collections/c-1/quotes').flush([seneca]);
    await settle();
  };

  beforeEach(async () => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideZonelessChangeDetection(),
        provideHttpClient(withInterceptors(apiInterceptors)),
        provideHttpClientTesting(),
        provideRouter(routes, withComponentInputBinding()),
        { provide: RETRY_DELAY_MS, useValue: 0 },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    TestBed.inject(AuthService).login('ada@example.test', 'pw').subscribe();
    http.expectOne('/api/auth/login').flush({ access_token: 'a', refresh_token: 'r', expires_in: 900 });
    fixture = TestBed.createComponent(App);
    el = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => http.verify());

  describe('delete a quote', () => {
    it('asks first, then deletes, goes to the list and says so', async () => {
      await openQuote();
      await click('Delete quote');
      expect(document.activeElement?.textContent).toBe('Yes, delete');
      http.expectNone((r) => r.method === 'DELETE'); // one click deletes nothing

      await click('Yes, delete');
      await answer('DELETE', '/api/quotes/7', null, 204);
      expect(router.url).toBe('/');
      expect(notice()).toBe('Quote 7 deleted.');
      http.expectOne((r) => r.url === '/api/quotes').flush([]);
    });

    it('Cancel deletes nothing', async () => {
      await openQuote();
      await click('Delete quote');
      await click('Cancel');
      expect(button('Delete quote')).toBe(document.activeElement);
    });

    it("explains a 403: somebody else's quote", async () => {
      await openQuote();
      await click('Delete quote');
      await click('Yes, delete');
      await answer('DELETE', '/api/quotes/7', null, 403);
      expect(alerts()).toBe('Only the person who added this quote can delete it.');
      expect(router.url).toBe('/quotes/7');
    });

    it('an expired login goes to the login page, and back here afterwards', async () => {
      await openQuote();
      await click('Delete quote');
      await click('Yes, delete');
      await answer('DELETE', '/api/quotes/7', null, 401);
      await answer('POST', '/api/auth/refresh', null, 401);
      expect(router.url).toBe('/login?returnUrl=%2Fquotes%2F7');
      expect(notice()).toBe('Your login expired. Log in again.');
    });

    it('is not offered when logged out', async () => {
      TestBed.inject(AuthService).signOut();
      await go('/quotes/7');
      await answer('GET', '/api/quotes/7', seneca);
      expect(button('Delete quote')).toBeUndefined();
      expect(button('Add to collection')).toBeUndefined();
    });
  });

  describe('add a quote to a collection', () => {
    it('sends the quote to the chosen collection and says so', async () => {
      await openQuote([work, { id: 'c-2', name: 'Home', items: [] }]);
      el.querySelector<HTMLSelectElement>('#collection-select')!.value = 'c-2';
      await click('Add to collection');
      const request = await answer('POST', '/api/collections/c-2/items', { id: 'c-2', name: 'Home', items: [] });
      expect(request.body).toEqual({ quoteId: 7 });
      expect(notice()).toBe('Quote 7 added to Home.');
      expect(await violations()).toEqual([]);
    });

    it("shows the API's own words when the quote is already there (409)", async () => {
      await openQuote();
      await click('Add to collection');
      await answer('POST', '/api/collections/c-1/items', work);
      await click('Add to collection');
      await answer('POST', '/api/collections/c-1/items', { title: 'Conflict', detail: 'Quote 7 is already in this collection.' }, 409);
      expect(alerts()).toBe('Quote 7 is already in this collection.');
      expect(notice()).toBe(''); // not the "added" of the first click
    });

    it('with no collections, points to the page that makes one', async () => {
      await openQuote([]);
      expect(button('make a collection')?.getAttribute('href')).toBe('/collections');
    });
  });

  describe('my collections', () => {
    const open = async (mine: unknown[] = [work]) => {
      await go('/collections');
      await answer('GET', '/api/collections', mine);
    };
    const create = async (name: string) => {
      const field = el.querySelector<HTMLInputElement>('#collection-name')!;
      field.value = name;
      field.dispatchEvent(new Event('input'));
      el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
      await settle();
    };

    it('needs a login', async () => {
      TestBed.inject(AuthService).signOut();
      await go('/collections');
      expect(router.url).toBe('/login?returnUrl=%2Fcollections');
    });

    it('lists them with their size', async () => {
      await open();
      expect(el.querySelector('li')!.textContent).toContain('Work');
      expect(el.querySelector('li')!.textContent).toContain('1 quote');
      expect(await violations()).toEqual([]);
    });

    it('creates one with a trimmed name and shows the new list', async () => {
      await open([]);
      expect(el.textContent).toContain('No collections yet.');
      await create('  Work ');
      expect((await answer('POST', '/api/collections', work, 201)).body).toEqual({ name: 'Work' });
      await answer('GET', '/api/collections', [work]);
      expect(notice()).toBe('Collection Work created.');
      expect(button('Work')?.getAttribute('href')).toBe('/collections/c-1');
    });

    it.each(['', '  ab  ', 'x'.repeat(81)])('does not send a name the API would refuse: "%s"', async (name) => {
      await open([]);
      await create(name);
      http.expectNone((r) => r.method === 'POST');
      expect(el.querySelector('#collection-name')!.getAttribute('aria-invalid')).toBe('true');
      expect(document.activeElement?.id).toBe('collection-name');
    });

    it('deletes one after asking', async () => {
      await open();
      await click('Delete Work');
      await click('Yes, delete');
      await answer('DELETE', '/api/collections/c-1', null, 204);
      await answer('GET', '/api/collections', []);
      expect(notice()).toBe('Collection Work deleted.');
    });

    it('"Try again" loads the list after an error', async () => {
      await open(); // first a normal answer, so only the reload below fails
      await go('/');
      http.expectOne((r) => r.url === '/api/quotes').flush([]);
      await go('/collections');
      await answer('GET', '/api/collections', null, 405);
      expect(alerts()).toContain('HTTP 405');
      await click('Try again');
      await answer('GET', '/api/collections', [work]);
      expect(alerts()).toBe('');
      expect(button('Work')).toBeDefined();
    });
  });

  describe('one collection', () => {
    it('shows its quotes, and removes one', async () => {
      await openCollection();
      expect(el.querySelector('h1')!.textContent).toBe('Work');
      expect(el.textContent).toContain('Luck is preparation.');
      expect(await violations()).toEqual([]);

      await click('Remove quote 7');
      await answer('DELETE', '/api/collections/c-1/items/7', null, 204);
      expect(el.textContent).toContain('No quotes here yet.');
      expect(notice()).toBe('Quote 7 removed from the collection.');
    });

    it('deletes the collection and goes back to the list', async () => {
      await openCollection();
      await click('Delete collection');
      await click('Yes, delete');
      await answer('DELETE', '/api/collections/c-1', null, 204);
      expect(router.url).toBe('/collections');
      await answer('GET', '/api/collections', []);
    });

    it("a 403 keeps the quote and says whose it is", async () => {
      await openCollection();
      await click('Remove quote 7');
      await answer('DELETE', '/api/collections/c-1/items/7', null, 403);
      expect(alerts()).toBe('Only the owner of this collection can change it.');
      expect(el.textContent).toContain('Luck is preparation.');
    });

    it('can be read without a login, with no buttons that change it', async () => {
      TestBed.inject(AuthService).signOut();
      await openCollection();
      expect(el.textContent).toContain('Luck is preparation.');
      expect(button('Remove quote 7')).toBeUndefined();
      expect(button('Delete collection')).toBeUndefined();
    });

    it('an unknown id says it was not found', async () => {
      await go('/collections/nope');
      http.expectOne('/api/collections/nope').flush(null, { status: 404, statusText: 'x' });
      http.match('/api/collections/nope/quotes'); // cancelled by the first failure
      await settle();
      expect(alerts()).toContain('not found');
    });
  });
});
