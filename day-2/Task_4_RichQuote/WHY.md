# Why a rich Quote

## What it bought

The rules now live in one place: `Quote.Create`. It requires a non-blank author of at most 200 characters and non-blank text of at most 1000, and it trims both. The constructor and setters are private, so any `Quote` I hold is valid. `QuoteInputValidator` still gives friendly blank-field errors, but `Create` is the authority, so the two can't drift apart. The 21 domain tests run without a database or HTTP.

## The bug it prevents

In the anemic version, `QuoteInputValidator` only checked for blanks. A 1,200-character text passed, `new Quote { ... }` saved it, and SQLite ignores `HasMaxLength`, so nothing else checked the length. A second path, such as an import job or a seed script, could skip the validator and write a 3,000-character author. Now `Create` rejects both, whichever caller builds the quote. Also, any code could run `quote.Text = "edited"` and silently rewrite history. That no longer compiles.

## What I pushed back on

Claude's output:
- added a `QuoteResult` type; I first made `Create` throw `DomainException`, like `Collection`, then switched to a generic `Result<T>` because the spec asks `Create` to *return* the quote or a domain error. It also returns every broken rule at once, so a bad author and a bad text show up in one 400 response.
- deleted the validator; I restored it
- added `FindForUpdateAsync`/`SaveAsync`; I kept `DeleteAsync`
- normalized `DateTimeKind`; I removed it
- reset the 1000-character text limit to 2000; I restored 1000
