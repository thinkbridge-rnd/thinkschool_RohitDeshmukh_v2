import { Location } from '@angular/common';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { AuthService } from './auth.service';
import { finishMicrosoftLogin } from './finish-microsoft-login';
import { apiInterceptors } from './http/api-interceptors';
import { AppError } from './http/app-error';
import { MSAL_CLIENT, MicrosoftLogin } from './microsoft-login.service';
import { NoticeService } from './notice.service';

const account = { homeAccountId: 'ada' };

/** Microsoft's library is replaced by a fake: these tests are about what our app does with its answers. */
describe('Microsoft login', () => {
  const msal = {
    handleRedirectPromise: vi.fn(),
    loginRedirect: vi.fn(),
    setActiveAccount: vi.fn(),
    getActiveAccount: vi.fn(() => account),
    acquireTokenSilent: vi.fn(),
    clearCache: vi.fn(),
  };
  const newClient = vi.fn(async () => msal);
  let http: HttpTestingController;
  let auth: AuthService;

  const finish = (hash: string) => TestBed.runInInjectionContext(() => finishMicrosoftLogin(hash));
  const turn = () => new Promise((done) => setTimeout(done));

  beforeEach(() => {
    sessionStorage.clear();
    vi.clearAllMocks();
    msal.handleRedirectPromise.mockResolvedValue(null);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors(apiInterceptors)),
        provideHttpClientTesting(),
        { provide: MSAL_CLIENT, useValue: newClient },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => http.verify());

  it('start: clears an unfinished login first, then asks for the write scope and remembers the page', async () => {
    await TestBed.inject(MicrosoftLogin).start('/quotes/new');

    const request = msal.loginRedirect.mock.calls[0][0];
    expect(request.scopes).toEqual([expect.stringMatching(/^api:\/\/.+\/quotes\.write$/)]);
    expect(request.state).toBe('/quotes/new');
    expect(msal.handleRedirectPromise.mock.invocationCallOrder[0]).toBeLessThan(msal.loginRedirect.mock.invocationCallOrder[0]);
  });

  it.each(['', '#', '#top', '#code=1'])('does nothing on a normal start of the app (%s)', async (hash) => {
    await finish(hash);
    expect(newClient).not.toHaveBeenCalled(); // so the library is not even downloaded
    expect(auth.signedIn()).toBe(false);
  });

  it('back from Microsoft: logged in, on the page the user wanted, and the token goes to the API', async () => {
    msal.handleRedirectPromise.mockResolvedValue({ accessToken: 'ms-1', state: '/quotes/new', account });
    await finish('#code=abc&state=xyz');

    expect(auth.signedIn()).toBe(true);
    expect(TestBed.inject(Location).path()).toBe('/quotes/new');
    TestBed.inject(HttpClient).get('/api/collections').subscribe();
    expect(http.expectOne('/api/collections').request.headers.get('Authorization')).toBe('Bearer ms-1');
  });

  it('a cancelled login says so and shows the login page', async () => {
    msal.handleRedirectPromise.mockRejectedValue(new Error('access_denied'));
    await finish('#error=access_denied&state=xyz');

    expect(auth.signedIn()).toBe(false);
    expect(TestBed.inject(Location).path()).toBe('/login');
    expect(TestBed.inject(NoticeService).message()).toContain('did not finish');
  });

  it('an answer nobody asked for logs nobody in', async () => {
    await finish('#code=stolen&state=xyz'); // MSAL returns null: this browser did not start a login
    expect(auth.signedIn()).toBe(false);
  });

  it('expired token: two calls share one renewal by Microsoft, and our own refresh is never called', async () => {
    auth.useMicrosoftToken('ms-1');
    msal.acquireTokenSilent.mockResolvedValue({ accessToken: 'ms-2' });
    const client = TestBed.inject(HttpClient);
    client.post('/api/a', {}).subscribe();
    client.post('/api/b', {}).subscribe();
    http.expectOne('/api/a').flush(null, { status: 401, statusText: 'x' });
    http.expectOne('/api/b').flush(null, { status: 401, statusText: 'x' });
    await vi.waitFor(() => expect(auth.token()).toBe('ms-2'));

    expect(msal.acquireTokenSilent).toHaveBeenCalledTimes(1);
    for (const url of ['/api/a', '/api/b']) {
      expect(http.expectOne(url).request.headers.get('Authorization')).toBe('Bearer ms-2');
    }
  });

  it('when Microsoft wants a real login again, the page gets the 401', async () => {
    auth.useMicrosoftToken('ms-1');
    msal.acquireTokenSilent.mockRejectedValue(new Error('interaction_required'));
    let error: unknown;
    TestBed.inject(HttpClient).post('/api/a', {}).subscribe({ error: (e) => (error = e) });
    http.expectOne('/api/a').flush(null, { status: 401, statusText: 'x' });
    await vi.waitFor(() => expect(error).toBeInstanceOf(AppError));

    expect((error as AppError).kind).toBe('unauthorized');
  });

  it('log out forgets the Microsoft login here and does not call our logout', async () => {
    auth.useMicrosoftToken('ms-1');
    let told: boolean | undefined;
    auth.logout().subscribe((value) => (told = value));
    expect(auth.signedIn()).toBe(false); // at once
    await turn();

    expect(msal.clearCache).toHaveBeenCalled();
    expect(told).toBe(true);
  });

  it('our own login still renews with our own refresh token', () => {
    auth.login('a@example.test', 'pw').subscribe();
    http.expectOne('/api/auth/login').flush({ access_token: 'a-1', refresh_token: 'r-1', expires_in: 900 });
    auth.refresh().subscribe();
    const request = http.expectOne('/api/auth/refresh');
    expect(request.request.body).toEqual({ refresh_token: 'r-1' });
    request.flush({ access_token: 'a-2', refresh_token: 'r-2', expires_in: 900 });
    expect(auth.token()).toBe('a-2');
    expect(msal.acquireTokenSilent).not.toHaveBeenCalled();
  });
});
