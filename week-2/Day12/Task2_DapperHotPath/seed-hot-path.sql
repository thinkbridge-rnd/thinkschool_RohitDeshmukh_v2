-- Hot-path data: 50,000 quotes (3 of them soft-deleted) and ONE collection holding 50 of them (the maximum a collection can hold).
-- Run AFTER the API has started once (it creates the database and tables). Prints the collection id to use in the URL.
--   docker exec -i sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$SA_PASSWORD" -d QuotesDapper -i /dev/stdin < seed-hot-path.sql
SET NOCOUNT ON;
DELETE FROM CollectionItems; DELETE FROM Collections; DELETE FROM Quotes;

INSERT INTO Quotes (Author, [Text], CreatedAt, IsDeleted, OwnerId)
SELECT CONCAT('Author ', (n % 500) + 1), CONCAT('Quote number ', n), SYSUTCDATETIME(), 0, NULL
FROM (SELECT TOP (50000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
      FROM sys.all_objects a CROSS JOIN sys.all_objects b) AS t;

DECLARE @id UNIQUEIDENTIFIER = NEWID();
INSERT INTO Collections (Id, Name, OwnerId, Version) VALUES (@id, 'Hot path', 'local|1', 50);

-- 50 quotes spread over the table (every 1000th id), added one minute apart
INSERT INTO CollectionItems (CollectionId, QuoteId, AddedAt)
SELECT TOP (50) @id, Id, DATEADD(MINUTE, ROW_NUMBER() OVER (ORDER BY Id), '2026-12-18T00:00:00')
FROM Quotes WHERE Id % 1000 = 0 ORDER BY Id;

-- soft-delete three of the 50, to prove the Dapper query respects the soft-delete rule too
UPDATE Quotes SET IsDeleted = 1 WHERE Id IN (SELECT TOP (3) QuoteId FROM CollectionItems WHERE CollectionId = @id ORDER BY AddedAt);

SELECT @id AS collectionId, (SELECT COUNT(*) FROM CollectionItems WHERE CollectionId = @id) AS items,
       (SELECT COUNT(*) FROM CollectionItems i JOIN Quotes q ON q.Id = i.QuoteId WHERE i.CollectionId = @id AND q.IsDeleted = 0) AS visibleQuotes;
