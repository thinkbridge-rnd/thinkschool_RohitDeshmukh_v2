CREATE DATABASE QuotesLab;
GO
USE QuotesLab;
GO
CREATE TABLE dbo.Quotes (
  Id        INT           NOT NULL,
  Author    NVARCHAR(200) NOT NULL,
  Text      NVARCHAR(1000) NOT NULL,
  CreatedAt DATETIME2     NOT NULL
);


WITH N AS (
  SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
  FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT dbo.Quotes (Id, Author, Text, CreatedAt)
SELECT n,
       CONCAT('Author ', n % 500),
       CONCAT('Generated quote ', n, ' ', REPLICATE('x', 50)),
       DATEADD(MINUTE, -n * 5, SYSUTCDATETIME())
FROM N;
SELECT COUNT(*) FROM dbo.Quotes;   -- expect 100000

SET STATISTICS IO ON;
SET STATISTICS TIME ON;