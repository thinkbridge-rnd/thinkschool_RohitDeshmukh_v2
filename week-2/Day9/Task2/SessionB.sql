-- SESSION B (tab 2). FIXED VERSION: B now locks account 1 FIRST, then account 2 (the SAME order as A).
USE IsoLab;

-- B1: transfer 10 from account 2 to account 1. Lock row 1 first (lowest Id first, same as A).
BEGIN TRAN;
UPDATE dbo.Accounts SET Balance = Balance + 10 WHERE Id = 1;

-- B2: now lock row 2. B holds row 1 and only WAITS for A to commit; A never needs anything B holds, so no cycle.
-- (run right after A2; B simply waits until A commits, then goes through)
UPDATE dbo.Accounts SET Balance = Balance - 10 WHERE Id = 2;
COMMIT;

-- Expected: no Msg 1205. Both transactions commit; the two transfers cancel out: balances 100, 100, 500.
