-- Before / after execution plans.   docker exec -i sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$SA_PASSWORD" < plan.sql
USE QuotesDropP99;
GO
SET SHOWPLAN_TEXT ON;
GO
-- BEFORE: one of the 500 per-author queries (the N+1). With no index on Author: Clustered Index Scan.
SELECT [q].[Text] FROM [Quotes] AS [q] WHERE [q].[IsDeleted] = 0 AND [q].[Author] = N'Author 1';
GO
-- AFTER: the single GROUP BY query. With IX_Quotes_Author_IsDeleted: ordered Index Scan + Stream Aggregate.
SELECT [q].[Author], COUNT(*) FROM [Quotes] AS [q] WHERE [q].[IsDeleted] = 0 GROUP BY [q].[Author];
GO
SET SHOWPLAN_TEXT OFF;
GO
SET STATISTICS IO ON;
GO
SELECT [q].[Text] FROM [Quotes] AS [q] WHERE [q].[IsDeleted] = 0 AND [q].[Author] = N'Author 1';
GO
SELECT [q].[Author], COUNT(*) FROM [Quotes] AS [q] WHERE [q].[IsDeleted] = 0 GROUP BY [q].[Author];
GO
