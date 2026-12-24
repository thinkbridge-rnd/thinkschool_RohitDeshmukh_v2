# Changes, day by day

## Day 13, task 1: Signals + zoneless + standalone
Commit `1fcaa0a` (21 Dec 2026)

- Created the Angular 21 app `quotes-ui` (standalone, zoneless).
- Added the `Quote` model and `QuotesService` (`GET /api/quotes?page=N&size=N`).
- Added the quotes list with `signal()`, `computed()` and one `effect()` (tab title).
- Added loading, error (Try again) and empty states, Previous / Next and page size.
- Added `proxy.conf.json` to call the API from `ng serve`.
- Added tests for the list.

## Day 13, task 2: A real component from a spec
Commit `a4e4c46` (21 Dec 2026)

- Added the quote detail component (`GET /api/quotes/{id}`), opened by the **View** button.
- Added loading, error and "quote does not exist" states.
- An old request is cancelled when a new quote is chosen.
- Added one look for the whole app: neutral colours, same spacing, Manrope font, phone layout.
- Added tests for the detail.

## Day 14, task 1: Reactive forms + accessibility
Commit `d037ef9` (22 Dec 2026)

- Added the reactive "add quote" form (`POST /api/quotes`) with the same rules as the API.
- Added labels, `aria-invalid`, `aria-describedby`, keyboard use and focus on the first error.
- Added messages for server errors (400, 401, 403, 500, no response).
- Added login (`POST /api/auth/login`), needed to save a quote.
- Added tests, including `axe` accessibility checks.

Extra changes I asked for (not part of the task text):

- Login on its own page `/login`, with a **Log out** button (`POST /api/auth/logout`).
- Add quote on its own page `/quotes/new`, protected by a route guard.
- Quote details on their own page `/quotes/:id`. The list keeps your page number.

## Day 14, task 2: Signal Forms preview
Commit `ae198f0` (22 Dec 2026)

- Added the same form with Signal Forms on `/quotes/new-signal`.
- Used my own `validate()` rule, because the built-in `required()` and `maxLength()` did not match the API.
- Added a link between the two forms.
- Added tests for the new page.

## Day 15: HttpClient + interceptors
Commit `5c70459` (23 Dec 2026)

- Added a contract test against the real API (`contract/`, `npm run test:contract`).
- Added `authInterceptor` (token only for `/api/`), `retryInterceptor` (GET only, 2 retries) and `errorInterceptor`.
- Added the `AppError` type with a friendly message and field errors. It replaces `problem.ts`.
- Changed the components to use `AppError`, and removed the manual token header.
- Added tests for the interceptors.
- The contract test passed 8 of 8 against the API on SQL Server.
- Fixed: after the error interceptor, the screens could not read errors, but the old tests still passed. The tests now use the same interceptors as the app.

## Day 16, task 1: Routing, lazy loading, guards
Commit `459da6e` (24 Dec 2026)

- Made four pages lazy (`loadComponent`). The guard (from Day 14) and the `/quotes/:id` route stay the same.
- Added `withViewTransitions()` and the same `view-transition-name` on the list and the detail page.
- The list remembers its last page, so the detail page can show the quote at once (needed for the transition).
- Added a message when a page cannot be downloaded.
- Added tests, and one contract check for `GET /api/quotes/{id}`.

## Day 16, task 2: State management, signals first
24 Dec 2026

- Added `QuotesStore`: one private signal with the list state, `computed()` values, and methods to change it.
- The list component now only shows the store. `ListPosition` is removed.
- Fixed: the old remembered list was not a signal, so `computed()` could not see it change.
- Wrote the rule for when to move to NgRx (in README).
- Added tests for the store, including concurrent updates.
