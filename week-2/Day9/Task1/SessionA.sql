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
-- Result: B reads 100 after waiting.

-- NON-REPEATABLE READ
DELETE dbo.Accounts; INSERT dbo.Accounts VALUES (1,100),(2,100),(3,500);   -- reset
-- A1: read the row inside a transaction
SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;
BEGIN TRAN;
SELECT Balance FROM dbo.Accounts WHERE Id = 1;                            -- 100
-- now run B2
-- A2: read the same row again, same transaction
SELECT Balance FROM dbo.Accounts WHERE Id = 1; COMMIT;                    -- 100
-- Result: A reads 100 then 100.

-- PHANTOM READ
DELETE dbo.Accounts; INSERT dbo.Accounts VALUES (1,100),(2,100),(3,500);   -- reset
-- A1: count the rows in a range inside a transaction
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN TRAN;
SELECT COUNT(*) FROM dbo.Accounts WHERE Balance >= 100;                   -- 3
-- now run B3
-- A2: count the same range again
SELECT COUNT(*) FROM dbo.Accounts WHERE Balance >= 100; COMMIT;            -- 3
-- Result: A counts 3 then 3.
