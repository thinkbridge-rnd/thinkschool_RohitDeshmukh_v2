import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter, withComponentInputBinding } from '@angular/router';
import axe from 'axe-core';

import { apiInterceptors } from './http/api-interceptors';
import { App } from './app';
import { routes } from './app.routes';

const seneca = { id: 7, author: 'Seneca', text: 'Luck is preparation.' };

describe('App: pages, login and logout', () => {
  let fixture: ComponentFixture<App>;
  let http: HttpTestingController;
  let router: Router;
  let el: HTMLElement;

  const settle = () => fixture.whenStable();
  const go = async (url: string) => {
    await router.navigateByUrl(url);
    await settle();
  };
  const click = async (label: string) => {
    const target = [...el.querySelectorAll<HTMLElement>('a, button')].find((e) => e.textContent!.trim() === label);
    expect(target, `a link or button "${label}"`).toBeDefined();
    target!.click();
    await settle();
  };
  const type = async (selector: string, value: string) => {
    const field = el.querySelector<HTMLInputElement>(selector)!;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await settle();
  };
  const notice = () => el.querySelector('[role=status].notice')!.textContent!.trim();
  const headerLabels = () => [...el.querySelectorAll('header a, header button')].map((e) => e.textContent!.trim());
  /** Answer whatever the list page is asking for. */
  const answerList = async () => {
    http.match((r) => r.url === '/api/quotes' && r.method === 'GET').forEach((r) => r.flush([seneca]));
    await settle();
  };
  const logIn = async () => {
    await type('#sign-in-email', 'ada@example.test');
    await type('#sign-in-password', 'not-a-real-password');
    el.querySelector<HTMLButtonElement>('app-sign-in button')!.click();
    await settle();
    http.expectOne('/api/auth/login').flush({ access_token: 'access-1', refresh_token: 'refresh-1', expires_in: 900 });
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
      ],
    });
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    fixture = TestBed.createComponent(App);
    el = fixture.nativeElement as HTMLElement;
    await go('/');
  });

  it('the home page has only the list: no detail and no login form', async () => {
    await answerList();
    expect(el.querySelector('app-quotes-list h1')?.textContent).toBe('Quotes');
    expect(el.querySelector('app-quote-detail')).toBeNull();
    expect(el.querySelector('app-sign-in')).toBeNull();
    expect(headerLabels()).toEqual(['All quotes', 'Collections', 'Add quote', 'Log in']);
  });

  it('"View" opens the quote on its own page, and Back returns to the list', async () => {
    await answerList();
    await click('View');
    expect(router.url).toBe('/quotes/7');
    http.expectOne('/api/quotes/7').flush(seneca);
    await settle();
    expect(el.querySelector('app-quote-detail blockquote')?.textContent).toContain('Luck is preparation.');
    expect(document.activeElement?.tagName).toBe('MAIN');

    await click('Back to all quotes');
    expect(router.url).toBe('/');
    await answerList();
  });

  it('keeps the list page and size when you come back from a quote', async () => {
    await answerList();
    const select = el.querySelector('select')!;
    select.value = '10';
    select.dispatchEvent(new Event('change'));
    await settle();
    await answerList();

    await go('/quotes/7');
    http.expectOne('/api/quotes/7').flush(seneca);
    await go('/');

    const request = http.expectOne((r) => r.url === '/api/quotes');
    expect(request.request.params.get('size')).toBe('10');
    request.flush([seneca]);
  });

  it.each(['abc', '0', '-1', '1.5'])('/quotes/%s says the quote does not exist and asks the API nothing', async (id) => {
    await answerList();
    await go(`/quotes/${id}`);
    expect(el.textContent).toContain('This quote does not exist.');
    http.expectNone((r) => r.url.startsWith('/api/quotes/'));
  });

  it('"Add quote" while logged out goes to login, then on to the add page', async () => {
    await click('Add quote');
    expect(router.url).toBe('/login?returnUrl=%2Fquotes%2Fnew');

    await logIn();
    expect(router.url).toBe('/quotes/new');
    expect(headerLabels()).toEqual(['All quotes', 'Collections', 'Add quote', 'Log out']);
    expect(document.activeElement?.id).toBe('quote-author');
  });

  it('ignores a returnUrl that points outside the app', async () => {
    await go('/login?returnUrl=%2F%2Fevil.example');
    await logIn();
    expect(router.url).toBe('/');
  });

  it('after adding a quote: its own page opens and a message says so', async () => {
    await go('/quotes/new');
    await logIn();
    await type('#quote-author', 'Seneca');
    await type('#quote-text', 'Luck is preparation.');
    el.querySelector<HTMLButtonElement>('app-create-quote button[type=submit]')!.click();
    await settle();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/quotes').flush(seneca, { status: 201, statusText: 'Created' });
    await settle();

    expect(router.url).toBe('/quotes/7');
    expect(notice()).toBe('Quote 7 by Seneca added.');
    http.expectOne('/api/quotes/7').flush(seneca);
  });

  it('log out revokes the refresh token, goes home and locks the add page again', async () => {
    await go('/quotes/new');
    await logIn();
    await click('Log out');

    const request = http.expectOne('/api/auth/logout');
    expect(request.request.body).toEqual({ refresh_token: 'refresh-1' });
    request.flush(null, { status: 204, statusText: 'No Content' });
    await settle();

    expect(router.url).toBe('/');
    expect(notice()).toBe('You are logged out.');
    expect(headerLabels()).toContain('Log in');

    await go('/quotes/new');
    expect(router.url).toContain('/login');
  });

  it('log out still logs out here when the server cannot be told, and says so', async () => {
    await go('/quotes/new');
    await logIn();
    await click('Log out');
    http.expectOne('/api/auth/logout').flush(null, { status: 500, statusText: 'x' });
    await settle();

    expect(headerLabels()).toContain('Log in');
    expect(notice()).toContain('the server could not be told');
  });

  it('expired login while saving: login page with an explanation, then the typed text is back', async () => {
    await go('/quotes/new');
    await logIn();
    await type('#quote-author', 'Seneca');
    await type('#quote-text', 'Luck is preparation.');
    el.querySelector<HTMLButtonElement>('app-create-quote button[type=submit]')!.click();
    await settle();
    http.expectOne((r) => r.method === 'POST' && r.url === '/api/quotes').flush(null, { status: 401, statusText: 'x' });
    http.expectOne('/api/auth/refresh').flush(null, { status: 401, statusText: 'x' });
    await settle();

    expect(router.url).toBe('/login?returnUrl=%2Fquotes%2Fnew');
    expect(notice()).toContain('Your login expired');
    await logIn();
    expect(el.querySelector<HTMLTextAreaElement>('#quote-text')!.value).toBe('Luck is preparation.');
  });

  it('the login page has no axe violations', async () => {
    await go('/login');
    const result = await axe.run(el, { rules: { 'color-contrast': { enabled: false } } });
    expect(result.violations.map((v) => v.id)).toEqual([]);
  });
});
