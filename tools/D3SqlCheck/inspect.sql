-- 仅在本次生成的 D3 验收库中执行。已取消的预约保留历史名单，不计入当前占位。
IF DB_NAME() NOT LIKE N'Venue2B[_]D3[_]%'
    THROW 50001, N'请选择 D3 验收库。', 1;

SELECT r.Id AS Booking, v.Name AS Venue, s.StartTime,
       CASE r.Status WHEN 0 THEN 'Pending' WHEN 4 THEN 'Cancelled' ELSE 'Other' END AS State,
       (SELECT COUNT(*) FROM OPENJSON(r.Participants)) AS Members,
       s.OccupiedCount AS Occupied, s.Capacity,
       DATEDIFF(minute, r.CancelledAt, s.StartTime) AS MinutesLeft,
       (SELECT COUNT(*) FROM dbo.ViolationRecords AS vr WHERE vr.ReservationId = r.Id) AS Violations
FROM dbo.Reservations AS r
JOIN dbo.VenueSlots AS s ON s.Id = r.VenueSlotId
JOIN dbo.Venues AS v ON v.Id = s.VenueId
ORDER BY s.StartTime, r.Id;

-- 按时段而非按单核对有效名单合计。未被预订的时段也要核对，预期返回零行。
WITH ActiveMembers AS (
    SELECT r.VenueSlotId, COUNT(*) AS Seats, COUNT(DISTINCT j.userId) AS People
    FROM dbo.Reservations AS r
    CROSS APPLY OPENJSON(r.Participants) WITH (userId nvarchar(450) '$.userId') AS j
    WHERE r.Status IN (0, 1)
    GROUP BY r.VenueSlotId
)
SELECT s.Id AS SlotId, s.Capacity, s.OccupiedCount, a.Seats, a.People
FROM dbo.VenueSlots AS s
LEFT JOIN ActiveMembers AS a ON a.VenueSlotId = s.Id
WHERE s.OccupiedCount <> COALESCE(a.Seats, 0)
   OR a.Seats <> a.People OR s.OccupiedCount > s.Capacity;
