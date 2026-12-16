-- SESSION B
USE IsoLab;

-- DIRTY READ (run between A1 and A2 of experiment 1)
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
SELECT Balance FROM dbo.Accounts WHERE Id = 1;                            -- returns 0 (A's uncommitted value), not the committed 100

-- NON-REPEATABLE READ (run between A1 and A2 of experiment 2)
UPDATE dbo.Accounts SET Balance = 200 WHERE Id = 1;                       -- commits immediately, nothing blocks it

-- PHANTOM READ (run between A1 and A2 of experiment 3)
INSERT dbo.Accounts VALUES (4, 150);                                      -- new row inside A's range; commits immediately
