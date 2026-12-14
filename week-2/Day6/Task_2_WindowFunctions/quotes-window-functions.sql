-- Per author: each quote with a running count and days since that author's previous quote (LAG).
WITH LiveQuotes AS (
    SELECT Id, Author, Text, CreatedAt
    FROM   Quotes
    WHERE  IsDeleted = 0
)
SELECT Author,
       CreatedAt,
       COUNT(*) OVER (PARTITION BY Author ORDER BY CreatedAt, Id)          AS RunningCount,
       CAST(julianday(CreatedAt)
          - julianday(LAG(CreatedAt) OVER (PARTITION BY Author ORDER BY CreatedAt, Id))
            AS INTEGER)                                                     AS DaysSincePrev,
       Text
FROM   LiveQuotes
ORDER  BY Author, CreatedAt, Id;
-- SQL Server: DATEDIFF(day, LAG(CreatedAt) OVER (...), CreatedAt) AS DaysSincePrev
