-- The per-author query the endpoint sends: its plan, then its page reads.
--   sqlcmd -C -S localhost -U sa -P "$SA_PASSWORD" -i plan.sql
USE QuotesProfile;
GO
SET SHOWPLAN_TEXT ON;
GO
SELECT [q].[Text] FROM [Quotes] AS [q] WHERE [q].[IsDeleted] = 0 AND [q].[Author] = N'Author 1';
GO
SET SHOWPLAN_TEXT OFF;
GO
SET STATISTICS IO ON;
GO
SELECT [q].[Text] FROM [Quotes] AS [q] WHERE [q].[IsDeleted] = 0 AND [q].[Author] = N'Author 1';
GO
