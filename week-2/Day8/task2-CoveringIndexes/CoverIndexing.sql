USE QuotesLab;
GO
-- PRINTS LOGICAL READS FOR THE QUERY EXECUTION PLAN
SET STATISTICS IO ON;
SET STATISTICS TIME ON;

CREATE UNIQUE CLUSTERED INDEX CX_Quotes_Id ON dbo.Quotes (Id);
CREATE NONCLUSTERED INDEX IX_Quotes_Author ON dbo.Quotes (Author);
CREATE NONCLUSTERED INDEX IX_Quotes_CreatedAt ON dbo.Quotes (CreatedAt);

-- DROP INDEX CX_Quotes_Id ON dbo.Quotes;
-- DROP INDEX IX_Quotes_Author ON dbo.Quotes;
-- DROP INDEX IX_Quotes_CreatedAt ON dbo.Quotes;

SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE Author = 'Author 42';

CREATE NONCLUSTERED INDEX IX_Quotes_Author
ON dbo.Quotes (Author)
INCLUDE (Text, CreatedAt)
WITH (DROP_EXISTING = ON);

SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE Author = 'Author 42';

SELECT i.name, ps.used_page_count AS pages
FROM sys.indexes i
JOIN sys.dm_db_partition_stats ps ON ps.object_id = i.object_id AND ps.index_id = i.index_id
WHERE i.object_id = OBJECT_ID('dbo.Quotes');

