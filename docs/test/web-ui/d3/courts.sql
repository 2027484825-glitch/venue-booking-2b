-- Supplemental Web demo data only. Run after SM.Web initializes a local WebD3_* database.
SET NOCOUNT ON;
SET XACT_ABORT ON;
IF ISNULL(CONVERT(int, SERVERPROPERTY('IsLocalDB')), 0) <> 1 OR DB_NAME() NOT LIKE 'WebD3[_]%'
    THROW 50001, 'Only a dedicated WebD3_* LocalDB database is supported.', 1;

DECLARE @courts TABLE (Name nvarchar(100) PRIMARY KEY, Sport nvarchar(50), Location nvarchar(200), Capacity int);
INSERT @courts VALUES
    (N'羽毛球馆 01 号场', N'羽毛球', N'体育中心 · 一层东区', 4),
    (N'室内篮球全场', N'篮球', N'综合体育馆 · 二层', 12),
    (N'红土网球场', N'网球', N'东操场 · 南侧', 4),
    (N'乒乓球室 03 号台', N'乒乓球', N'体育中心 · 二层西区', 4),
    (N'羽毛球馆 02 号场', N'羽毛球', N'体育中心 · 一层西区', 4),
    (N'室外篮球半场', N'篮球', N'西操场 · 北侧', 8);

DECLARE @today datetime2 = CONVERT(date, GETDATE());
BEGIN TRANSACTION;
INSERT dbo.Venues (Name, Type, Location, IsActive, CreatedAt)
SELECT c.Name, c.Sport, c.Location, 1, SYSDATETIME()
FROM @courts c
WHERE NOT EXISTS (SELECT 1 FROM dbo.Venues WITH (UPDLOCK, HOLDLOCK) WHERE Name = c.Name);
DECLARE @added int = @@ROWCOUNT;

-- Match the seven-day schedule without resetting existing occupancy or reopening inactive venues.
INSERT dbo.VenueSlots (VenueId, StartTime, EndTime, Capacity, OccupiedCount)
SELECT v.Id, t.StartTime, DATEADD(hour, 1, t.StartTime), c.Capacity, 0
FROM @courts c
JOIN dbo.Venues v ON v.Name = c.Name AND v.Type = c.Sport AND v.Location = c.Location AND v.IsActive = 1
CROSS JOIN (VALUES (0),(1),(2),(3),(4),(5),(6)) d(dayOffset)
CROSS JOIN (VALUES (8),(9),(10),(11),(12),(13),(14),(15),(16),(17),(18),(19),(20),(21)) h(startHour)
CROSS APPLY (VALUES (DATEADD(hour, h.startHour + 24 * d.dayOffset, @today))) t(StartTime)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.VenueSlots s WITH (UPDLOCK, HOLDLOCK)
    WHERE s.VenueId = v.Id AND s.StartTime = t.StartTime
);
DECLARE @slots int = @@ROWCOUNT;
COMMIT TRANSACTION;
SELECT @added AS AddedVenues, @slots AS AddedSlots;
