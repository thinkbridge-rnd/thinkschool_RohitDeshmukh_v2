-- Mirrors the Quotes table from QuotesDbContext (Id, Author, Text, CreatedAt, IsDeleted).
CREATE TABLE Quotes (
  Id        INTEGER PRIMARY KEY AUTOINCREMENT,
  Author    TEXT NOT NULL,
  Text      TEXT NOT NULL,
  CreatedAt TEXT NOT NULL,
  IsDeleted INTEGER NOT NULL DEFAULT 0
);
INSERT INTO Quotes (Author, Text, CreatedAt, IsDeleted) VALUES
 ('Marcus Aurelius','You have power over your mind.','2026-01-05 09:00:00',0),
 ('Marcus Aurelius','The impediment to action advances action.','2026-03-12 10:30:00',0),
 ('Marcus Aurelius','Waste no more time arguing.','2026-06-20 08:15:00',0),
 ('Seneca','We suffer more in imagination than in reality.','2026-02-01 12:00:00',0),
 ('Seneca','Luck is what happens when preparation meets opportunity.','2026-05-09 17:45:00',0),
 ('Epictetus','It is not things that trouble us, but our judgments.','2026-04-02 07:20:00',0),
 ('Epictetus','No man is free who is not master of himself.','2026-07-14 19:05:00',0),
 ('Epictetus','First say to yourself what you would be.','2026-08-01 11:11:00',0),
 ('Epictetus','Deleted quote - must be ignored.','2026-12-01 11:11:00',1),
 ('Ada Lovelace','The more I study, the more insatiable do I feel my genius for it to be.','2026-09-09 09:09:09',0),
 ('Grace Hopper','The most dangerous phrase is: we have always done it this way.','2026-10-10 10:10:10',0),
 ('Grace Hopper','A ship in port is safe, but that is not what ships are for.','2026-11-11 11:11:11',0),
 ('Alan Turing','We can only see a short distance ahead.','2026-03-03 03:03:03',0),
 ('Linus Torvalds','Talk is cheap. Show me the code.','2026-05-05 05:05:05',0),
 ('Donald Knuth','Premature optimization is the root of all evil.','2026-06-06 06:06:06',0),
 ('Edsger Dijkstra','Simplicity is prerequisite for reliability.','2026-01-20 20:20:20',0);
