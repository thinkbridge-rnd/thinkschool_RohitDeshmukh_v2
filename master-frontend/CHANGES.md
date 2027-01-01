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

## Small list and form changes
25 Dec 2026

- Removed the "quotes on this page / longest quote" line.
- Gave the arrow in the Per page dropdown proper space.
- Moved Previous / Next to the bottom. The page number can be typed to jump, and it shows the total pages.
- The button now says "View". The quote number is at the top of the card, without "#".
- The add-quote pages have "Reactive form" and "Signal form" buttons at the top, instead of links at the bottom.
- API: `GET /api/quotes` also sends an `X-Total-Count` header. The body is the same as before.

## Token refresh
25 Dec 2026

- The access token lasts 15 minutes. When a call gets 401, the app now asks `/api/auth/refresh` for a new pair and sends the call again.
- A refresh token works only once, so calls that fail together share one refresh. Sending it twice would revoke the whole token family.
- If the refresh is refused, the user is asked to log in again, as before.

## Stay logged in after a reload
25 Dec 2026

- The tokens are now also saved in `sessionStorage`. A reload keeps you logged in; closing the tab or logging out removes them.
- The price: any script running on the page could read them. Keeping them only in memory was safer.
- Do not use the browser's "Duplicate tab" while logged in: both tabs would hold the same refresh token, and using it twice logs both out.

## Date on the quote page
25 Dec 2026

- The quote page shows "Created on". The API already sends the date, so the API did not change.
- "Created by" is not shown: the API does not send who added a quote.
- The quote page heading is now "Quote 1" (it was "Quote detail"), and "(quote #1)" after the author is gone.
- In the list, the number is on the same line as the quote.
- The message after adding a quote says "Quote 7 by Seneca added.", without "#".

## Day 17: live on Azure Static Web Apps
25 Dec 2026

- Added `staticwebapp.config.json` (opening `/quotes/1` directly works), an icon and a page description.
- Added a small Function (`week-3/quotes-gateway/`) as the site's `/api`, with a managed identity.
- Added a GitHub workflow that tests, builds and uploads the app.
- Fixed: the API rejected the Function's token (no role). Reading worked only because it is open. Added the `quotes.read` app role, and `/api/whoami` to prove it (401 before, 403 after).
- Fixed: `/robots.txt` answered with the app's page, so Lighthouse SEO was 91.
- Added the custom domain `quotes.seerohit.works`.

## Delete, collections and Microsoft login
30 Dec 2026

- Quote page: a **Delete quote** button that asks first. The API does not say who added a quote, so the button is there for every logged-in user, and a 403 shows "Only the person who added this quote can delete it."
- New pages `/collections` (create, open, delete) and `/collections/:id` (its quotes, remove, delete).
- Quote page: **Add to collection**. If the quote is already there (409), the page shows the API's own message.
- Login page: **Log in with Microsoft**, with Microsoft's library `@azure/msal-browser`. It is a separate download, only when used.
- API (`master-project`): added `GET /api/collections`, which returns only the caller's own collections. There was no way to list them before.
- One place for failed deletes and adds (`failed-action.service.ts`): an expired login goes to the login page and comes back.
- Added both addresses of the app (local and live) to the `QuotesApi` app registration in Entra.
- Tested with a real Microsoft login: create, delete, a new token after a 401, and log out.
- Fixed while testing on a phone size: a long collection name made the quote page wider than the screen.
- Gateway (`week-3/quotes-gateway`): lets `DELETE` and `/api/collections` through. Tested on this computer with every call the app makes.
- Not live yet: the new gateway and API must still be published to Azure.

## A clearer look
30 Dec 2026

- One main button on each page (dark). Other buttons are outlined, and delete, remove and log out are quiet. "Yes, delete" is red.
- The header is a real menu now: the page you are on is underlined, and it fits on one line on a phone.
- Every page has the same width, so nothing jumps when you move between pages.
- Quote page: the quote is the biggest text. "Quote 1" is a small label above it.
- List: the whole card opens the quote, and "Per page" is next to the title.
- Collections: lines between the rows, and the name box and **Create** are on one line.
- Fields have a darker border, so they are easier to see (3:1 contrast).
- Sharp corners everywhere (two values in `styles.css`).
- Same colours and font as before. No new libraries.

## Quotes as cards
31 Dec 2026

- The quotes are cards in a grid: 3 in a row on a desktop, 2 on a tablet, 1 on a phone. The author and **View** are at the bottom of every card.
- 6, 12 or 24 per page (it was 5, 10 or 20), so the rows are full.
- A very long quote stops after 6 lines in the grid. The quote page shows all of it.
- The header and the grid are 960px wide. The other pages stay 640px, which is easier to read.

## Delete only on my quotes, and an easier "Add to collection"
31 Dec 2026

- **Delete quote** is only on quotes you added. The API now says `mine: true` or `false` with each single quote.
- The quote page says who added the quote: "Added by alice.morgan", or "Added by you". The API sends only the part of the email before the @, because everybody can read quotes.
- An expired login gets a 401 on that call, so the app renews the login first. Without this, the button would disappear from your own quotes after 15 minutes.
- **Add to collection** opens a list of your collections. Click one and the quote is in it: the row says "Added". Collections that already have the quote say "Added" too.
- The same button is on every card of the list, only when you are logged in. The collections are loaded when you open the list, not for every card.
- My collections: **New collection** is on top, and every collection below it has its own card. The whole card opens the collection.
- The API must be published before this version of the app. With the old API, nobody sees **Delete quote**.

## "Back" goes to the page I came from
31 Dec 2026

- On a quote, **Back** returns to the previous page: the list, or the collection I opened it from. Before, it always went to the list.
- With no previous page (a shared link or a reload), or after the login page or the "add quote" form, it goes to the list.

## Simpler and faster
31 Dec 2026

I counted the SQL commands of every call on my local SQL Server.

| Call | Before | After | Why |
|---|---|---|---|
| Add a quote to a collection | 4 | 3 | The permission check already loaded the collection. `FindAsync` uses that copy |
| Remove a quote from a collection | 3 | 2 | The same |
| Delete a quote (in 2 collections) | 7 | 6 | Delete first. If nothing was deleted, stop. No extra read before |

- Shorter comments and less CSS. The app looks and works the same.
- Left as it is, because it is fast with 1,000 quotes: counting all quotes for "Page 1 of N", and no index on `CollectionItems.QuoteId`. Look again when there are far more quotes.

## The quotes list is cached (HybridCache)
31 Dec 2026

The API keeps each page of the list, so it does not ask the database every time. 50 users, 10 seconds, on my laptop:

| | Before | After |
|---|---|---|
| Requests per second | about 1,900 | about 19,600 |
| Usual answer time | 23 ms | 2 ms |
| SQL queries | about 38,000 | 2 |
| SQL queries when 100 users open the same new page together | 200 | 2 |

- Adding or deleting a quote clears the list, so the change shows at once.
- It works with memory only. Redis is optional: set `Redis:ConnectionString` when more than one copy of the API runs. Without Redis, another copy can show the old list for up to 10 seconds.
- Measure it again with `master-project/scripts/load-test.sh`.

## Service Bus and the outbox
31 Dec 2026

- Adding a quote also saves a row in `OutboxMessages`, in the same transaction. Every 5 seconds the API sends the new rows to Service Bus.
- The audit worker reads each message and writes a log line. The mail worker comes later.
- If Service Bus is down or not set up, adding a quote still works. The message waits in the outbox and is sent later.
- A message can arrive twice. `ProcessedMessages` remembers the finished ones, so the work is done once.
- On my machine I use the free emulator. The command is at the top of `master-project/servicebus-emulator/docker-compose.yml`.
