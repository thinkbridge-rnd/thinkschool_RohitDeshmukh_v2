-- SESSION B (tab 2). BAD VERSION: B locks account 2 first, then account 1 (the OPPOSITE order of A).
USE IsoLab;

-- B1: transfer 10 from account 2 to account 1. Lock row 2 first.
BEGIN TRAN;
UPDATE dbo.Accounts SET Balance = Balance - 10 WHERE Id = 2;

-- B2: now lock row 1. A holds it, so B WAITS here = DEADLOCK
-- (run right after A2; SQL Server kills one session within a few seconds)
UPDATE dbo.Accounts SET Balance = Balance + 10 WHERE Id = 1;
COMMIT;

-- If B is the victim: Msg 1205 "chosen as the deadlock victim". 
