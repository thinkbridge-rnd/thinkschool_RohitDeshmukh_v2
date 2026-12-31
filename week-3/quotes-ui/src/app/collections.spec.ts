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

const seneca = { id: 7, author: 'Seneca', text: 'Luck is preparation.', mine: true };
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
    [...el.querySelectorAll<HTMLElement>('main a, main button')].find((e) => [e.textContent!.trim().replace(/\s+/g, ' '), e.getAttribute('aria-label')].includes(label));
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

  const openQuote = async (quote: unknown = seneca) => {
    await go('/quotes/7');
    await answer('GET', '/api/quotes/7', quote);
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

    it.each([
      [{ createdBy: 'alice.morgan', mine: false }, 'Added by alice.morgan on 30 Dec 2026'],
      [{ createdBy: 'ada', mine: true }, 'Added by you on 30 Dec 2026'],
      [{ createdBy: null, mine: false }, 'Added on 30 Dec 2026'],
    ])('says who added it: %o', async (who, expected) => {
      await openQuote({ ...seneca, createdAt: '2026-12-30T10:00:00Z', ...who });
      expect(el.querySelector('.created')!.textContent).toBe(expected);
    });

    it("is not offered on somebody else's quote, but adding it to a collection is", async () => {
      await openQuote({ ...seneca, mine: false });
      expect(button('Delete quote')).toBeUndefined();
      expect(button('Add to collection')).toBeDefined();
    });

    it('a login that cannot be renewed still shows the quote, as a visitor', async () => {
      await go('/quotes/7');
      await answer('GET', '/api/quotes/7', null, 401);
      await answer('POST', '/api/auth/refresh', null, 401);
      const again = await answer('GET', '/api/quotes/7', { ...seneca, mine: false });
      expect(again.headers.has('Authorization')).toBe(false);
      expect(el.textContent).toContain('Luck is preparation.');
      expect(TestBed.inject(AuthService).signedIn()).toBe(false);
    });
  });

  describe('add a quote to a collection', () => {
    const empty = { id: 'c-2', name: 'Home', items: [] };
    const withQuote = { ...empty, items: work.items };
    const openList = async (mine: unknown[]) => {
      await click('Add to collection');
      await answer('GET', '/api/collections', mine);
    };
    const panel = () => el.querySelector('app-add-to-collection .panel');

    it('opens a list; a click on a collection adds the quote and the row says so', async () => {
      await openQuote();
      http.expectNone('/api/collections'); // asked only when the list is opened
      await openList([work, empty]);
      expect(button('Add to collection')!.getAttribute('aria-expanded')).toBe('true');

      await click('Home');
      expect((await answer('POST', '/api/collections/c-2/items', withQuote)).body).toEqual({ quoteId: 7 });
      expect(panel()!.querySelector('[role=status]')!.textContent).toBe('Quote 7 added to Home.');
      expect(button('Home Added')).toBeDefined();
      expect(await violations()).toEqual([]);
    });

    it('a collection that already has the quote says "Added" and sends nothing', async () => {
      await openQuote();
      await openList([work]);
      await click('Work Added');
      http.expectNone((r) => r.method === 'POST');
    });

    it("shows the API's own words on a 409, for example a full collection", async () => {
      await openQuote();
      await openList([empty]);
      await click('Home');
      await answer('POST', '/api/collections/c-2/items', { title: 'Conflict', detail: 'This collection is full.' }, 409);
      expect(alerts()).toBe('This collection is full.');
      expect(button('Home')).toBeDefined(); // not "Added"
    });

    it('closes with Escape (focus goes back to the button) and with a click outside', async () => {
      await openQuote();
      await openList([empty]);
      button('Home')!.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
      await settle();
      expect(panel()).toBeNull();
      expect(document.activeElement).toBe(button('Add to collection'));

      await openList([empty]);
      el.querySelector<HTMLElement>('blockquote')!.click();
      await settle();
      expect(panel()).toBeNull();
    });

    it('with no collections, points to the page that makes one', async () => {
      await openQuote();
      await openList([]);
      expect(button('Make a collection')?.getAttribute('href')).toBe('/collections');
    });

    it('is on the cards of the list too, but only when logged in', async () => {
      await go('/');
      http.expectOne((r) => r.url === '/api/quotes').flush([seneca]);
      await settle();
      await openList([empty]);
      await click('Home');
      await answer('POST', '/api/collections/c-2/items', withQuote);
      expect(router.url).toBe('/'); // the card itself was not opened
      expect(await violations()).toEqual([]);

      TestBed.inject(AuthService).signOut();
      await settle();
      expect(button('Add to collection')).toBeUndefined();
      expect(button('View')).toBeDefined();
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

    it('"Back" on a quote returns to the collection it was opened from', async () => {
      await openCollection();
      await click('View');
      await answer('GET', '/api/quotes/7', seneca);
      expect(button('Back')!.getAttribute('href')).toBe('/collections/c-1');
      await click('Back');
      http.expectOne('/api/collections/c-1').flush(work);
      http.expectOne('/api/collections/c-1/quotes').flush([seneca]);
      expect(router.url).toBe('/collections/c-1');
    });

    it.each(['/login', '/quotes/new', null])('"Back" goes to the list when the page before was %s', async (before) => {
      const auth = TestBed.inject(AuthService);
      if (before === '/login') auth.signOut(); // logged in, this page is not shown
      if (before) await go(before);
      expect(router.url).toBe(before ?? '/');
      await openQuote();
      expect(button('Back')!.getAttribute('href')).toBe('/');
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
