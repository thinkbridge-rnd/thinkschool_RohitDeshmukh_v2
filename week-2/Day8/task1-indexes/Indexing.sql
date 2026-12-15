USE QuotesLab;
GO

-- PRINTS LOGICAL READS FOR THE QUERY EXECUTION PLAN
SET STATISTICS IO ON;
SET STATISTICS TIME ON;

-- Baseline Queries on the Heap

SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE Id = 77777;                          -- Q1
SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE Author = 'Author 42';                -- Q2
SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE CreatedAt >= DATEADD(DAY,-1,SYSUTCDATETIME()); -- Q3


CREATE UNIQUE CLUSTERED INDEX CX_Quotes_Id ON dbo.Quotes (Id);

-- Re Running the same queries after creating the clustered index:
SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE Id = 77777; 

-- DROP INDEX CX_Quotes_Id ON dbo.Quotes;

CREATE NONCLUSTERED INDEX IX_Quotes_Author ON dbo.Quotes (Author);

SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE Author = 'Author 42';

CREATE NONCLUSTERED INDEX IX_Quotes_CreatedAt ON dbo.Quotes (CreatedAt);

SELECT Id, Author, Text, CreatedAt FROM dbo.Quotes WHERE CreatedAt >= DATEADD(DAY,-1,SYSUTCDATETIME()); -- Q3

-- DROP INDEX CX_Quotes_Id ON dbo.Quotes;
-- DROP INDEX IX_Quotes_CreatedAt ON dbo.Quotes;
-- DROP INDEX IX_Quotes_Author ON dbo.Quotes;

INSERT dbo.Quotes (Id, Author, Text, CreatedAt)
SELECT n + 100000, CONCAT('Author ', n % 500), CONCAT('New ', n, REPLICATE('x', 50)), SYSUTCDATETIME()
FROM (SELECT TOP (20000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
      FROM sys.all_objects a CROSS JOIN sys.all_objects b) x;
DELETE dbo.Quotes WHERE Id > 100000;   -- clean up, then repeat


