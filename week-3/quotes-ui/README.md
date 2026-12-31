# Quotes UI

An Angular 21 app for my Quotes API (the .NET API from Week 1).
You can see quotes, open one quote, add and delete quotes, and keep quotes in your own collections.
You can log in with an email and password, or with a Microsoft work account.

This file is what we did from Day 13 (21 December 2026) on.

## How to run

You need two terminals.

1. Start SQL Server (Docker), then the API (from the repo root). Put your SQL password in place of `<your-sql-password>`. The API listens on `http://localhost:5071`.

```bash
docker start sqlserver
```

```bash
cd master-project/QuotesApi
Database__Password='<your-sql-password>' dotnet run --launch-profile http
```

2. Start the app.

```bash
cd week-3/quotes-ui
npm install
npm start
```

Open `http://localhost:4200`.
To log in, use the seed user of the API: the email is `Seed:Email` in `appsettings.Development.json`, and the password is your `Seed:Password` user-secret.
The login is saved in `sessionStorage`: a reload keeps you logged in, and closing the tab logs you out.

Tests and build:

```bash
npx ng test --watch=false
npx ng build
```

Contract test (the API must be running). It calls the real API. With a user it runs all 9 checks, without one it skips 1.

```bash
CONTRACT_EMAIL='<email>' CONTRACT_PASSWORD='<password>' npm run test:contract
```

## Live on Azure

https://quotes.seerohit.works (also https://purple-ocean-0542b7a00.6.azurestaticapps.net)

`Browser -> Static Web App -> /api -> Function (managed identity) -> Quotes API -> Azure SQL`

- The Function is in `week-3/quotes-gateway/`. It passes quote, collection and login calls to the API. The API decides who may delete or change something.
- A logged-in user's own token goes through. Reading without a login uses the Function's identity, so there is no stored secret.
- The Function's identity has one app role, `quotes.read`. `/api/whoami` tries a write with it: 403 means the API accepts the identity.
- `.github/workflows/deploy-swa.yml` tests, builds and uploads the app. The Function and the API are deployed by hand.

## Pages

| Address | What is there | Login needed |
|---|---|---|
| `/` | Quotes as cards, 6 / 12 / 24 per page. Logged in: also add one to a collection | No |
| `/quotes/:id` | One quote. Logged in: also add it to a collection, and delete it if you added it | No |
| `/login` | Email and password, or Microsoft | No |
| `/quotes/new` | Add a quote (reactive form) | Yes |
| `/quotes/new-signal` | Add a quote (Signal Forms) | Yes |
| `/collections` | Your collections: create, open, delete | Yes |
| `/collections/:id` | One collection and its quotes. The owner can remove quotes or delete it | No |

Only the home page is in the first download. The other pages are downloaded when you first open them (lazy loading).

## API calls used

| Call | Used for |
|---|---|
| `GET /api/quotes?page=N&size=N` | The list. Returns a plain array of `{ id, author, text }`, and the number of all quotes in the `X-Total-Count` header |
| `GET /api/quotes/{id}` | One quote, with `createdBy` (the name of who added it, never the whole email) and `mine` (is that the logged-in user?). A missing quote is 404 with an empty body, an expired token is 401 |
| `POST /api/quotes` | Add a quote. Needs the token |
| `DELETE /api/quotes/{id}` | Delete a quote. 403 if somebody else added it |
| `GET /api/collections` | The logged-in user's own collections (new in the API) |
| `POST /api/collections` | Create a collection. The name has 3 to 80 characters |
| `GET /api/collections/{id}` and `/quotes` | One collection, and the quotes in it |
| `DELETE /api/collections/{id}` | Delete a collection. 403 if it is not yours |
| `POST /api/collections/{id}/items` | Add a quote. 409 if it is already there, or the collection has 50 quotes |
| `DELETE /api/collections/{id}/items/{quoteId}` | Remove a quote from a collection |
| `POST /api/auth/login` | Returns the access token and refresh token |
| `POST /api/auth/refresh` | When the access token has expired (401): returns a new pair |
| `POST /api/auth/logout` | Revokes the refresh token |

**Proxy, not CORS.** The API has no CORS setup. `proxy.conf.json` forwards `/api` to the API, so the browser only talks to `localhost:4200`.
This works only with `ng serve`. A deployed app will need CORS or a linked backend (Day 17).

## Login with Microsoft

1. **Log in with Microsoft** sends the browser to Microsoft's page. This app never sees the password.
2. Microsoft sends the browser back to `/` with a one-time code. `finish-microsoft-login.ts` swaps it for an access token.
3. From there it is the same as our own login: `authInterceptor` adds the token, and the API checks it.
4. When the token expires, Microsoft's library (MSAL) gets a new one. It is downloaded only when somebody uses it.

It works because the Entra app registration `QuotesApi` lists the address of this app under **Single-page application**:
`http://localhost:4200/` for this computer, and `https://quotes.seerohit.works/` for the live site.
**Log out** forgets the login in this app. The browser stays logged in to Microsoft itself.

The live site needs two more things: the new API version and the new gateway version must be published to Azure.

## What we did

### Day 13, task 1: signals, zoneless, standalone
- Created the app: standalone components (no NgModules), zoneless.
- Made the quotes list with loading, error and empty states, and Previous / Next.
- Shows values made from the state with `computed()`.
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

| Interceptor | What it does |
|---|---|
| `errorInterceptor` | Turns every failure into one `AppError` with a friendly message |
| `authInterceptor` | Adds the token, only to our own `/api/` calls |
| `retryInterceptor` | Retries a failed `GET` 2 times (after 0.5 s, then 1 s). Never a `POST`, so no double quotes |

The order in `api-interceptors.ts` matters. The answer comes back bottom to top, so the error interceptor sees a failure last, after the retries.

### Day 16: routing, lazy loading, guards
- Made the login, quote and both add pages lazy (`loadComponent`). The first download went from 359 kB to 285 kB.
- The guard from Day 14 runs before the download: if you are logged out, the add page code is not fetched.
- Added a View Transition: the quote you click moves from the list to its page, and back. Turned off for reduced motion.
- If a page cannot be downloaded, the app now says so.

### Day 16: state management, signals first
- Moved the list state into one `QuotesStore` (`quotes-list/quotes.store.ts`). It replaces `ListPosition`.
- The state is one private signal. Components read it and call methods (`load`, `next`, `previous`, `setSize`).

**When I would move to a store library (NgRx)**
- Stay with a signals service while one feature owns the data and few places change it (today: one list).
- Move to NgRx SignalStore when 3 or more unrelated features change the same data, or I write the same loading and error code a third time.
- Move to the full NgRx Store only if I need a log of every action, or many people share the same state.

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
| The View Transition only faded: the new page still said "Loading" when the browser took its picture | The list remembers its last page, so the quote is drawn at once and then refreshed |
| The remembered list was a plain field read inside `computed()`, so `computed()` could not see it change | The list state is now a signal in `QuotesStore` |

## Angular things I learned

- **Signals:** `signal()` holds a value, `computed()` works out a value from it, `effect()` is for things outside Angular.
- **Zoneless:** no zone.js. The screen updates when a signal changes or a user event happens.
- **Old requests:** `switchMap` cancels the old request, so a slow answer cannot replace a newer one.
- **Templates:** `@if`, `@switch`, and `@for` with `track`.
- **`inject()`** instead of constructor injection.
- **Routing:** route params and query params can come in as component inputs. A guard protects a page.
- **Forms:** reactive forms use `FormGroup` and `FormControl`. In Signal Forms the data is just a signal.
- **Lazy loading:** `loadComponent` with `import()`. A guard runs before the code is downloaded.
- **View Transitions:** `withViewTransitions()`, and the same `view-transition-name` on both pages.
- **Accessibility:** use `aria-disabled` on a button while saving, so keyboard focus is not lost.

## Main files (`src/app`)

| File or folder | What it does |
|---|---|
| `app.ts`, `app.routes.ts` | Header, messages and routes |
| `pages/` | Home, quote, login, add quote, add quote (Signal Forms) |
| `quotes-list/`, `quote-detail/` | The list, its store, and one quote |
| `create-quote/` | The reactive form and its rules |
| `form-switch/` | The Reactive / Signal form buttons |
| `sign-in/` | The login form |
| `microsoft-login.service.ts`, `finish-microsoft-login.ts` | Login with Microsoft |
| `pages/collections/`, `pages/collection/`, `add-to-collection/` | Everything with collections |
| `confirm-button/` | A delete button that asks first |
| `failed-action.service.ts` | What to show when a delete or add fails |
| `quotes.service.ts`, `collections.service.ts`, `auth.service.ts` | Calls to the API |
| `http/` | Interceptors and the `AppError` type |
| `auth.guard.ts` | Protects the pages that need a login |

## Tests

117 tests with Vitest, plus 9 contract tests that call the real API. They cover the list, the detail, both forms, login and logout, delete, collections, the Microsoft login and the page routes.
They also run `axe` for accessibility. The 117 tests use a fake HTTP backend. Only the contract tests call the real API. 8 of them passed against SQL Server on 23 December. All 9 passed on SQLite on 24 December.

## Not done yet

- A check with a screen reader (VoiceOver).
- Microsoft login on the live site. It is tested only on this computer.
- The new gateway and API are not published to Azure yet, so delete and collections work only on this computer.
