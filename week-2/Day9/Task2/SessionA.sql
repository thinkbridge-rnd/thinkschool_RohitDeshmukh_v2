-- SESSION A
IF DB_ID(N'IsoLab') IS NULL
	CREATE DATABASE IsoLab;
GO
USE IsoLab;
CREATE TABLE dbo.Accounts (Id INT PRIMARY KEY, Balance INT NOT NULL);

USE IsoLab;

-- SETUP : write deadlock details to the SQL Server error log
DBCC TRACEON (1222, -1);

DELETE dbo.Accounts; INSERT dbo.Accounts VALUES (1,100),(2,100),(3,500); -- reset

-- A1: transfer 10 from account 1 to account 2. Lock row 1 first.
BEGIN TRAN;
UPDATE dbo.Accounts SET Balance = Balance - 10 WHERE Id = 1;
-- now run B1

-- A2: now lock row 2. B holds it, so A WAITS here.
UPDATE dbo.Accounts SET Balance = Balance + 10 WHERE Id = 2;
COMMIT;

-- FIXED VERSION: A and B both lock account 1 first, then account 2. Expected: no Msg 1205, both commit (balances end at 100, 100, 500).
-- (In the bad version, whichever session SQL Server picks as victim gets Msg 1205 and is rolled back automatically; no ROLLBACK is needed.)


-- THE DEADLOCK GRAPH
EXEC xp_readerrorlog 0, 1, N'deadlock-list';
EXEC xp_readerrorlog 0, 1, N'victim';

-- CLEAN UP 
-- DBCC TRACEOFF (1222, -1);
