-- Author membership is INFERRED: an author is "in" a collection if any of their quotes is.
-- Path: Collections -> CollectionItems -> Quotes. Soft-deleted quotes are ignored by hand.
WITH CollectionAuthors AS (
  SELECT DISTINCT c.Name AS CollectionName, q.Author
  FROM Collections c
  JOIN CollectionItems ci ON ci.CollectionId = c.Id
  JOIN Quotes q           ON q.Id = ci.QuoteId AND q.IsDeleted = 0
)
-- Q1: authors in BOTH 'classic' and 'modern'  -> INTERSECT
SELECT Author FROM CollectionAuthors WHERE CollectionName = 'classic'
INTERSECT
SELECT Author FROM CollectionAuthors WHERE CollectionName = 'modern'
ORDER BY Author;

-- Q2: authors with live quotes that are in NO collection -> EXCEPT
SELECT Author FROM Quotes WHERE IsDeleted = 0
EXCEPT
SELECT q.Author FROM CollectionItems ci JOIN Quotes q ON q.Id = ci.QuoteId WHERE q.IsDeleted = 0
ORDER BY Author;

-- Q3: every author that appears in ANY collection -> UNION
WITH CollectionAuthors AS (
  SELECT DISTINCT c.Name AS CollectionName, q.Author
  FROM Collections c JOIN CollectionItems ci ON ci.CollectionId = c.Id
  JOIN Quotes q ON q.Id = ci.QuoteId AND q.IsDeleted = 0
)
SELECT Author FROM CollectionAuthors WHERE CollectionName = 'classic'
UNION
SELECT Author FROM CollectionAuthors WHERE CollectionName = 'modern'
ORDER BY Author;
