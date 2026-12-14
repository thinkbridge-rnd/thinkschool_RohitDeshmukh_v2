-- Q1: authors who have quotes but NO tagged quote  -> EXCEPT
SELECT Author FROM Quotes WHERE IsDeleted = 0
EXCEPT
SELECT q.Author FROM Quotes q JOIN QuoteTags qt ON qt.QuoteId = q.Id WHERE q.IsDeleted = 0
ORDER BY Author;

-- Q2: authors in BOTH the 'classic' and 'modern' sets  -> INTERSECT
SELECT Author FROM AuthorSets WHERE SetName = 'classic'
INTERSECT
SELECT Author FROM AuthorSets WHERE SetName = 'modern'
ORDER BY Author;

-- Q3: combined DISTINCT tag list across two categories ('topic' and 'mood')  -> UNION
SELECT Name FROM Tags WHERE Category = 'topic'
UNION
SELECT Name FROM Tags WHERE Category = 'mood'
ORDER BY Name;
