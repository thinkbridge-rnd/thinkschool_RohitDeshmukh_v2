# Quotes UI

An Angular 21 app for my Quotes API (the .NET API from Week 1).
You can see quotes, open one quote, log in, add a quote and log out.

This file is what we did on Day 13, 14 and 15 (21 to 23 December 2026).

## How to run

You need two terminals.

1. Start SQL Server (Docker), then the API (from the repo root). Put your SQL password in place of `<your-sql-password>`. The API listens on `http://localhost:5071`.

```bash
cd master-project/QuotesApi
Database__Password='<your-sql-password>' dotnet run --launch-profile http
```

2. Start the app.

```bash
cd week-3/quotes-ui
npm install
npx ng serve --proxy-config proxy.conf.json
```

Open `http://localhost:4200`.
To log in, use the seed user of the API: the email is `Seed:Email` in `appsettings.Development.json`, and the password is your `Seed:Password` user-secret.
If you reload the page you are logged out, because the token is kept only in memory.

Tests and build:

```bash
npx ng test --watch=false
npx ng build
npm run test:contract    # needs the API running
```

## Pages

| Address | What is there | Login needed |
|---|---|---|
| `/` | List of quotes, 5 / 10 / 20 per page | No |
| `/quotes/:id` | One quote | No |
| `/login` | Email and password | No |
| `/quotes/new` | Add a quote (reactive form) | Yes |
| `/quotes/new-signal` | Add a quote (Signal Forms) | Yes |

## API calls used

| Call | Used for |
|---|---|
| `GET /api/quotes?page=N&size=N` | The list. Returns a plain array of `{ id, author, text }` |
| `GET /api/quotes/{id}` | One quote. A missing quote is 404 with an empty body |
| `POST /api/quotes` | Add a quote. Needs the token |
| `POST /api/auth/login` | Returns the access token and refresh token |
| `POST /api/auth/logout` | Revokes the refresh token |

**Proxy, not CORS.** The API has no CORS setup. `proxy.conf.json` forwards `/api` to the API, so the browser only talks to `localhost:4200`.
This works only with `ng serve`. A deployed app will need CORS or a linked backend (Day 17).

## What we did

### Day 13, task 1: signals, zoneless, standalone
- Created the app: standalone components (no NgModules), zoneless.
- Made the quotes list with loading, error and empty states, and Previous / Next.
- Shows the count and the longest quote with `computed()`.
- Used `effect()` only once, to set the browser tab title.

### Day 13, task 2: list and detail
- Added the quote detail: click **View** to open a quote.
- Added a clean look: neutral colours, the same spacing everywhere, Manrope font, works on a phone.

### Day 14, task 1: reactive form and accessibility
- Added the "add quote" form with the same rules as the API: both fields required (only spaces is not allowed), author up to 200 and quote up to 1000 characters.
- Accessibility: labels, `aria-invalid`, `aria-describedby`, keyboard use, and focus goes to the first wrong field.
- Then changes I asked for:
  - Login moved to its own page, with a **Log out** button.
  - Adding a quote moved to its own page.
  - Quote details moved to their own page. The list remembers your page number when you come back.
- A route guard sends you to login if you are not logged in, and brings you back after.

### Day 14, task 2: Signal Forms
- Built the same form again with Signal Forms (preview), small and simple.
- Kept both forms so they can be compared.

### Day 15: HttpClient and interceptors
- First wrote a contract test against the real API (`contract/`).
- Added three interceptors in `src/app/http/`: errors to one `AppError` type, token header, retry for GET only.
- Components now show a friendly message from `AppError`.

## Problems we found and fixed

| Problem | Fix |
|---|---|
| Calls to the Azure API through the proxy gave HTTP 500 | Added `changeOrigin: true` in `proxy.conf.json` |
| "View" on the same quote did not try again after an error | Added a **Try again** button that forces a new request |
| With the API off, the form's "Cannot reach the API" message never showed (the proxy answers 500, not 0) | For 0 and 500+ it now says it could not confirm the save, and to check the list |
| "Your quote was not saved" could be wrong, and trying again could save it twice | Same fix as above |
| Signal Forms `required()` accepts only spaces | Wrote my own `validate()` rule that trims first |
| Signal Forms `maxLength()` cuts long pasted text | Same rule |
| After the error interceptor, every error said "Something unexpected went wrong" while the tests still passed | Components read `AppError`, and tests use the same interceptors as the app |

## Angular things I learned

- **Signals:** `signal()` holds a value, `computed()` works out a value from it, `effect()` is for things outside Angular.
- **Zoneless:** no zone.js. The screen updates when a signal changes or a user event happens.
- **Old requests:** `switchMap` cancels the old request, so a slow answer cannot replace a newer one.
- **Templates:** `@if`, `@switch`, and `@for` with `track`.
- **`inject()`** instead of constructor injection.
- **Routing:** route params and query params can come in as component inputs. A guard protects a page.
- **Forms:** reactive forms use `FormGroup` and `FormControl`. In Signal Forms the data is just a signal.
- **Accessibility:** use `aria-disabled` on a button while saving, so keyboard focus is not lost.

## Main files (`src/app`)

| File or folder | What it does |
|---|---|
| `app.ts`, `app.routes.ts` | Header, messages and routes |
| `pages/` | Home, quote, login, add quote, add quote (Signal Forms) |
| `quotes-list/`, `quote-detail/` | The list and one quote |
| `create-quote/` | The reactive form and its rules |
| `sign-in/` | The login form |
| `quotes.service.ts`, `auth.service.ts` | Calls to the API |
| `http/` | Interceptors and the `AppError` type |
| `auth.guard.ts` | Protects the add pages |

## Tests

65 tests with Vitest, plus 8 contract tests that call the real API. They cover the list, the detail, both forms, login and logout, and the page routes.
They also run `axe` for accessibility. The 65 tests use a fake HTTP backend. Only the contract tests call the real API.

## Not done yet

- A check with a screen reader (VoiceOver).
- Lazy loading of pages and View Transitions (Day 16).
- Deploy to Azure Static Web Apps (Day 17).
