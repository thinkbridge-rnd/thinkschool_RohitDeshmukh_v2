/**
 * Characterization test: it pins what the running Quotes API really does today, so the UI is built on facts.
 * It calls a real API (no mocks). It is not part of `ng test`; run it with `npm run test:contract`.
 *
 *   API_URL            default http://localhost:5071
 *   CONTRACT_EMAIL     optional: a user of that API, to also check the POST /api/quotes validation
 *   CONTRACT_PASSWORD  optional
 */
import { describe, expect, it } from 'vitest';

const API = process.env['API_URL'] ?? 'http://localhost:5071';
const EMAIL = process.env['CONTRACT_EMAIL'];
const PASSWORD = process.env['CONTRACT_PASSWORD'];

const postJson = (path: string, body: unknown, token?: string) =>
  fetch(`${API}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: JSON.stringify(body),
  });

const aQuote = { id: expect.any(Number), author: expect.any(String), text: expect.any(String) };

describe('GET /api/quotes', () => {
  it('returns a plain array of { id, author, text }', async () => {
    const response = await fetch(`${API}/api/quotes?page=1&size=3`);

    expect(response.status).toBe(200);
    const quotes = (await response.json()) as unknown[];
    expect(Array.isArray(quotes)).toBe(true);
    expect(quotes.length, "needs at least one quote, or the shape check below proves nothing").toBeGreaterThan(0);
    expect(quotes.length).toBeLessThanOrEqual(3);
    for (const quote of quotes) expect(quote).toMatchObject(aQuote);
  });

  it('GET /api/quotes/{id} returns the same quote the list showed (the detail route)', async () => {
    const [first] = (await (await fetch(`${API}/api/quotes?page=1&size=1`)).json()) as { id: number }[];

    const response = await fetch(`${API}/api/quotes/${first.id}`);

    expect(response.status).toBe(200);
    expect(await response.json()).toMatchObject({ ...aQuote, id: first.id });
  });

  it('returns an empty array past the last page', async () => {
    const response = await fetch(`${API}/api/quotes?page=100000&size=5`);

    expect(response.status).toBe(200);
    expect(await response.json()).toEqual([]);
  });

  it('does NOT answer 4xx for a bad size: it clamps it', async () => {
    const response = await fetch(`${API}/api/quotes?page=1&size=0`);

    expect(response.status).toBe(200);
    expect(((await response.json()) as unknown[]).length).toBeLessThanOrEqual(1);
  });
});

describe('errors', () => {
  it('a missing quote is 404 with an EMPTY body (no ProblemDetails)', async () => {
    const response = await fetch(`${API}/api/quotes/2147483647`);

    expect(response.status).toBe(404);
    expect(await response.text()).toBe('');
  });

  it('creating without a token is 401', async () => {
    const response = await postJson('/api/quotes', { author: 'A', text: 'B' });

    expect(response.status).toBe(401);
  });

  it('a bad request is 400 ValidationProblemDetails, with field names in PascalCase', async () => {
    const response = await postJson('/api/auth/login', { email: '', password: '' });

    expect(response.status).toBe(400);
    expect(response.headers.get('content-type')).toContain('application/problem+json');
    expect(await response.json()).toMatchObject({
      title: expect.any(String),
      status: 400,
      errors: { Email: [expect.any(String)], Password: [expect.any(String)] },
    });
  });

  it('a wrong password is 401 ProblemDetails with a title', async () => {
    const response = await postJson('/api/auth/login', { email: 'nobody@example.test', password: 'wrong' });

    expect(response.status).toBe(401);
    expect(await response.json()).toMatchObject({ status: 401, title: 'Invalid email or password.' });
  });

  it.runIf(EMAIL && PASSWORD)('an empty quote is 400 with errors for Author and Text', async () => {
    const login = await postJson('/api/auth/login', { email: EMAIL, password: PASSWORD });
    expect(login.status).toBe(200);
    const { access_token } = (await login.json()) as { access_token: string };

    const response = await postJson('/api/quotes', { author: '', text: '' }, access_token); // creates nothing

    expect(response.status).toBe(400);
    expect(await response.json()).toMatchObject({
      errors: { Author: [expect.any(String)], Text: [expect.any(String)] },
    });
  });
});
