-- 在 SSMS 选中程序输出的独立验收库后执行。只读，全部一起运行。
IF DB_NAME() NOT LIKE N'Venue2B[_]D2[_]%'
    THROW 50001, N'请选择本次运行生成的 Venue2B_D2_ 开头的数据库。', 1;

SELECT DB_NAME() AS [验收库], MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;

SELECT v.Name AS [场地], COUNT(DISTINCT CAST(s.StartTime AS date)) AS [天数],
       COUNT(s.Id) AS [时段数], MIN(s.Capacity) AS [最低容量], MAX(s.Capacity) AS [最高容量],
       MIN(CAST(s.StartTime AS time(0))) AS [最早开始], MAX(CAST(s.EndTime AS time(0))) AS [最晚结束],
       SUM(s.OccupiedCount) AS [占位合计]
FROM dbo.Venues AS v LEFT JOIN dbo.VenueSlots AS s ON v.Id=s.VenueId
GROUP BY v.Id,v.Name ORDER BY v.Id;

SELECT (SELECT COUNT(*) FROM dbo.VenueSlots) AS [总时段],
       (SELECT COUNT(*) FROM dbo.AspNetUsers) AS [账号数],
       (SELECT COUNT(*) FROM dbo.AspNetRoles) AS [角色数],
       (SELECT COUNT(*) FROM sys.tables WHERE name IN ('Participant','Participants')) AS [参与者独立表数],
       (SELECT COUNT(*) FROM dbo.Reservations) AS [回滚后预约数];

SELECT t.name AS [表名], c.name AS [列名], TYPE_NAME(c.system_type_id) AS [类型],
       c.max_length AS [字节数_负1表示MAX]
FROM sys.columns AS c JOIN sys.tables AS t ON c.object_id=t.object_id
WHERE c.name IN ('Participants','RowVersion') ORDER BY t.name,c.name;
