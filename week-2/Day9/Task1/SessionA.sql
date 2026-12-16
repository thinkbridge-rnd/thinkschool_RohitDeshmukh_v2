-- SESSION A 
CREATE DATABASE IsoLab;
GO
USE IsoLab;
CREATE TABLE dbo.Accounts (Id INT PRIMARY KEY, Balance INT NOT NULL);

DELETE dbo.Accounts; INSERT dbo.Accounts VALUES (1,100),(2,100),(3,500);   -- reset

-- DIRTY READ
-- A1: change the balance but do NOT commit yet
BEGIN TRAN; UPDATE dbo.Accounts SET Balance = 0 WHERE Id = 1;
-- now run B1
-- A2: undo the change. The 0 never became real; the committed balance is still 100.
ROLLBACK;
-- Result: B1 (READ UNCOMMITTED) read 0, a value that was rolled back = DIRTY READ.

-- NON-REPEATABLE READ
DELETE dbo.Accounts; INSERT dbo.Accounts VALUES (1,100),(2,100),(3,500);   -- reset
-- A1: read the row inside a transaction
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
BEGIN TRAN;
SELECT Balance FROM dbo.Accounts WHERE Id = 1;                            -- 100
-- now run B2
-- A2: read the same row again, same transaction
SELECT Balance FROM dbo.Accounts WHERE Id = 1; COMMIT;                    -- 200
-- Result: 100 then 200 for the same row in one transaction = NON-REPEATABLE READ.

-- PHANTOM READ
DELETE dbo.Accounts; INSERT dbo.Accounts VALUES (1,100),(2,100),(3,500);   -- reset
-- A1: count the rows in a range inside a transaction
SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;
BEGIN TRAN;
SELECT COUNT(*) FROM dbo.Accounts WHERE Balance >= 100;                   -- 3
-- now run B3
-- A2: count the same range again
SELECT COUNT(*) FROM dbo.Accounts WHERE Balance >= 100; COMMIT;            -- 4
-- Result: 3 then 4, a new row appeared in the range = PHANTOM READ (REPEATABLE READ locks only rows already read).
