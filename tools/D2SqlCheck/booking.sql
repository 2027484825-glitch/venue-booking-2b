-- SSMS 连接本机 .\SQLEXPRESS，按 F5 整段执行。只读，不修改预约或名额。
-- 核对网页上的 1 号预约，体育馆1号场，2026-12-31 08:00 至 09:00。
USE [Venue2B_Web_D2];
IF DB_NAME() <> N'Venue2B_Web_D2'
    THROW 50001, N'请连接网页使用的 Venue2B_Web_D2 数据库。', 1;

DECLARE @id int = 1, @slot int = 15;
DECLARE @json nvarchar(max), @owner nvarchar(450);

SELECT @json = r.Participants, @owner = r.RequesterId
FROM dbo.Reservations AS r
JOIN dbo.VenueSlots AS s ON s.Id = r.VenueSlotId
JOIN dbo.Venues AS v ON v.Id = s.VenueId
WHERE r.Id = @id AND s.Id = @slot AND v.Name = N'体育馆1号场'
  AND s.StartTime = '2026-12-31T08:00:00' AND s.EndTime = '2026-12-31T09:00:00';

IF @@ROWCOUNT = 0
    THROW 50002, N'未找到对应预约，请核对库名、预约编号、场地和时段。无需再次提交。', 1;
IF COALESCE(ISJSON(@json), 0) <> 1 OR LEFT(LTRIM(@json), 1) <> N'['
    THROW 50003, N'此预约的 Participants 为空或不是有效的 JSON 数组。', 1;

-- 结果 1：预约与时段。已占是整个时段的占位数，名单人数只统计本单。
SELECT DB_NAME() AS [数据库], r.Id AS [预约号], v.Name AS [场地],
       CONVERT(char(16), s.StartTime, 120) AS [开始], CONVERT(char(5), s.EndTime, 108) AS [结束],
       CASE r.Status WHEN 0 THEN N'待审核' WHEN 1 THEN N'已通过'
            WHEN 2 THEN N'已拒绝' WHEN 3 THEN N'已完成' WHEN 4 THEN N'已取消' ELSE N'未知' END AS [状态],
       s.Capacity AS [容量], s.OccupiedCount AS [已占], s.Capacity-s.OccupiedCount AS [剩余],
       (SELECT COUNT(*) FROM OPENJSON(@json)) AS [名单人数]
FROM dbo.Reservations AS r
JOIN dbo.VenueSlots AS s ON s.Id = r.VenueSlotId
JOIN dbo.Venues AS v ON v.Id = s.VenueId
WHERE r.Id = @id AND s.Id = @slot;

-- 结果 2：逐人检查 JSON 内的 userId、姓名及发起人标记。
SELECT CONVERT(int, j.[key])+1 AS [序号], u.UserName AS [注册账号],
       JSON_VALUE(j.value, '$.displayName') AS [名单姓名],
       JSON_VALUE(j.value, '$.isInitiator') AS [发起人标记],
       CASE WHEN u.Id IS NULL THEN N'账号未匹配'
            WHEN JSON_VALUE(j.value, '$.displayName') IS NULL OR JSON_VALUE(j.value, '$.displayName') <> u.DisplayName THEN N'姓名需核对'
            WHEN u.Id = @owner AND JSON_VALUE(j.value, '$.isInitiator') = 'true' THEN N'发起人一致'
            WHEN u.Id <> @owner AND JSON_VALUE(j.value, '$.isInitiator') = 'false' THEN N'参与者一致'
            ELSE N'发起人标记需核对' END AS [与账号及预约核对],
       JSON_VALUE(j.value, '$.joinedAt') AS [加入时间]
FROM OPENJSON(@json) AS j
LEFT JOIN dbo.AspNetUsers AS u ON u.Id = JSON_VALUE(j.value, '$.userId')
ORDER BY CONVERT(int, j.[key]);

-- 结果 3：数据库中保存的原始名单。只取本单，不查询登录凭据。
SELECT ISJSON(@json) AS [有效JSON], COUNT(DISTINCT JSON_VALUE(j.value, '$.userId')) AS [不同用户数],
       COUNT(CASE WHEN JSON_VALUE(j.value, '$.isInitiator') = 'true' THEN 1 END) AS [发起人数],
       @json AS [Participants原文]
FROM OPENJSON(@json) AS j;
