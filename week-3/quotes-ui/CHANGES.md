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
Not committed yet (23 Dec 2026)

- Added a contract test against the real API (`contract/`, `npm run test:contract`).
- Added `authInterceptor` (token only for `/api/`), `retryInterceptor` (GET only, 2 retries) and `errorInterceptor`.
- Added the `AppError` type with a friendly message and field errors. It replaces `problem.ts`.
- Changed the components to use `AppError`, and removed the manual token header.
- Added tests for the interceptors.
