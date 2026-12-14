-- Each author: quote count + most-recent quote, one statement, CTEs (no correlated subquery in SELECT).
WITH LiveQuotes AS (            -- mirrors the EF soft-delete filter: !IsDeleted
    SELECT Id, Author, Text, CreatedAt
    FROM   Quotes
    WHERE  IsDeleted = 0
),
Counts AS (                     -- one row per author: how many quotes
    SELECT Author, COUNT(*) AS QuoteCount
    FROM   LiveQuotes
    GROUP  BY Author
),
Ranked AS (                     -- rank each author's quotes, newest = 1
    SELECT Author, Text, CreatedAt,
           ROW_NUMBER() OVER (PARTITION BY Author ORDER BY CreatedAt DESC, Id DESC) AS rn
    FROM   LiveQuotes
)
SELECT c.Author,
       c.QuoteCount,
       r.CreatedAt AS LatestAt,
       r.Text      AS LatestQuote
FROM   Counts c
JOIN   Ranked r ON r.Author = c.Author AND r.rn = 1
ORDER  BY c.QuoteCount DESC, c.Author
LIMIT  10;                      -- SQL Server: replace with  SELECT TOP (10) ...
