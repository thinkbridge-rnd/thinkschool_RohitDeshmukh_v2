-- 50,000 quotes across 500 authors (100 each), one set-based INSERT.
-- Run once after the API has created the database (it migrates on startup):
--   sqlcmd -C -S localhost -U sa -P "$SA_PASSWORD" -i seed.sql
USE QuotesProfile;
DELETE FROM Quotes;
INSERT INTO Quotes (Author, [Text], CreatedAt, IsDeleted)
SELECT CONCAT('Author ', (n % 500) + 1), CONCAT('Quote number ', n), SYSUTCDATETIME(), 0
FROM (SELECT TOP (50000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
      FROM sys.all_objects a CROSS JOIN sys.all_objects b) AS t;
SELECT COUNT(*) AS quotes, COUNT(DISTINCT Author) AS authors FROM Quotes;
GO
