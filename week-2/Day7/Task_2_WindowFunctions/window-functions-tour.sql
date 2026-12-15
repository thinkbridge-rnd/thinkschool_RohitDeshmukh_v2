-- Extra: all the functions the piece names, side by side (SQLite 3.25+/SQL Server 2012+).
WITH LiveQuotes AS (SELECT Id, Author, CreatedAt FROM Quotes WHERE IsDeleted = 0)
SELECT Author, CreatedAt,
  ROW_NUMBER() OVER w                      AS row_num,      -- 1,2,3 never ties
  RANK()       OVER (ORDER BY CreatedAt DESC) AS rank_global, -- ties share a rank, then a gap
  LAG(CreatedAt)  OVER w                   AS prev_at,      -- previous row in the partition
  LEAD(CreatedAt) OVER w                   AS next_at,      -- next row in the partition
  COUNT(*)     OVER w                      AS running_count -- running total
FROM LiveQuotes
WINDOW w AS (PARTITION BY Author ORDER BY CreatedAt, Id)   -- SQL Server has no WINDOW clause: repeat the OVER(...)
ORDER BY Author, CreatedAt;
