using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SM.Domain.Entities;
using SM.Infrastructure;
using SM.Infrastructure.Identity;
using SM.Infrastructure.Persistence;
using SM.Infrastructure.Persistence.Repositories;

// 只在本机 SQL Server Express 新建独立验收库。保留库供 SSMS 复查。
Console.OutputEncoding = new System.Text.UTF8Encoding(false);
var name = $"Venue2B_D2_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid().ToString("N")[..6]}";
var cs = $@"Server=.\SQLEXPRESS;Database={name};Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=15";
Console.WriteLine($"Database: {name}    EF Core: {typeof(DbContext).Assembly.GetName().Version}");
try
{
    var builder = WebApplication.CreateBuilder();
    builder.Logging.ClearProviders();
    builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["ConnectionStrings:DefaultConnection"] = cs,
        ["Database:UseInMemory"] = "false",
        ["Seed:Enabled"] = "true",
        ["Seed:AdminPassword"] = "Aa1!" + Guid.NewGuid().ToString("N"),
        ["Seed:UserPassword"] = "Bb2!" + Guid.NewGuid().ToString("N")
    });
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddIdentityInfrastructure();
    await using var app = builder.Build();
    var today = DateTime.Today;
    // 复用 Web 启动时的迁移与种子入口，独立检查，不监听 HTTP 端口。
    for (var pass = 1; pass <= 2; pass++)
    {
        Console.WriteLine($"Starting initialization {pass}/2");
        await app.Services.InitializeDatabaseAsync(app.Configuration);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Check(db.Database.IsSqlServer() && db.Database.GetDbConnection().Database == name,
            "SQL Server / " + name);
        await CheckSeed(db, today);
        Console.WriteLine($"PASS {pass}/2: 3 venues, 294 slots, 5 accounts, 2 roles");
    }

    await CheckReservations(cs);
    Console.WriteLine("PASS: D2 SQL Server checks completed");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine("FAIL: " + error.GetType().Name + " / " + error.Message);
    if (error.InnerException != null) Console.Error.WriteLine(error.GetBaseException().Message);
    return 1;
}

static void Check(bool ok, string detail)
{
    if (!ok) throw new InvalidOperationException(detail);
}

static async Task CheckSeed(ApplicationDbContext db, DateTime today)
{
    var migrations = await db.Database.GetAppliedMigrationsAsync();
    Console.WriteLine("Applied migrations: " + string.Join(", ", migrations));
    Check(migrations.Contains("20261229132246_InitialCreate") &&
          !(await db.Database.GetPendingMigrationsAsync()).Any(), "首次迁移未应用或仍有待执行迁移");
    var schema = await db.Database.SqlQueryRaw<int>("""
        SELECT CASE WHEN
          NOT EXISTS (SELECT 1 FROM sys.tables WHERE name IN ('Participant','Participants'))
          AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID('dbo.Reservations')
              AND name='Participants' AND TYPE_NAME(system_type_id)='nvarchar' AND max_length=-1)
          AND 4=(SELECT COUNT(*) FROM sys.columns WHERE name='RowVersion' AND system_type_id=189
              AND object_id IN (OBJECT_ID('dbo.VenueSlots'), OBJECT_ID('dbo.Reservations'),
                  OBJECT_ID('dbo.BookingRestrictions'), OBJECT_ID('dbo.SwapRequests')))
          THEN 1 ELSE 0 END AS [Value]
        """).ToListAsync();
    Check(schema.Single() == 1, "Participants 列、独立表或四处 RowVersion 不符合预期");
    Console.WriteLine("PASS: InitialCreate, Participants column only, 4 rowversion columns");

    var venues = await db.Venues.AsNoTracking().ToListAsync();
    var slots = await db.VenueSlots.AsNoTracking().ToListAsync();
    var capacity = new Dictionary<string, int> { ["体育馆1号场"] = 3, ["体育馆2号场"] = 1, ["羽毛球馆"] = 4 };
    foreach (var venue in venues)
        Console.WriteLine($"Venue #{venue.Id}: slots={slots.Count(s => s.VenueId == venue.Id)}");
    Check(venues.Count == 3 && venues.Select(v => v.Name).ToHashSet().SetEquals(capacity.Keys), "场地不匹配");
    Check(slots.Count == 294, $"时段应为 294，实际为 {slots.Count}");
    foreach (var venue in venues)
    {
        var byStart = slots.Where(s => s.VenueId == venue.Id).ToDictionary(s => s.StartTime);
        for (int day = 0; day < 7; day++)
        for (int hour = 8; hour < 22; hour++)
        {
            var start = today.AddDays(day).AddHours(hour);
            Check(byStart.TryGetValue(start, out var s) && s.EndTime == start.AddHours(1)
                && s.Capacity == capacity[venue.Name] && s.OccupiedCount == 0, $"{venue.Name} 时段异常 {start:g}");
        }
    }
    var members = await (from user in db.Users
                         join link in db.UserRoles on user.Id equals link.UserId
                         join role in db.Roles on link.RoleId equals role.Id
                         select new { user.UserName, Role = role.Name }).ToListAsync();
    var expected = new[] { "admin@campus.local/Admin", "user1@campus.local/User",
        "user2@campus.local/User", "user3@campus.local/User", "user4@campus.local/User" };
    Check(await db.Users.CountAsync() == 5 && await db.Roles.CountAsync() == 2 &&
          members.Select(m => $"{m.UserName}/{m.Role}").ToHashSet().SetEquals(expected), "账号或角色关联异常");
}

static async Task CheckReservations(string connection)
{
    string? executed = null;
    var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection)
        .LogTo(message => executed = message, new[] { RelationalEventId.CommandExecuted }).Options;
    await using var db = new ApplicationDbContext(options);
    var users = await db.Users.AsNoTracking().ToDictionaryAsync(u => u.UserName!);
    var a = users["user1@campus.local"];
    var b = users["user2@campus.local"];
    var c = users["user3@campus.local"];
    var now = DateTime.Now;
    var slot = await db.VenueSlots.Where(s => s.StartTime > now && s.Capacity >= 2)
        .OrderBy(s => s.StartTime).ThenBy(s => s.Id).FirstAsync();
    var slotId = slot.Id;
    await using (var tx = await db.Database.BeginTransactionAsync())
    {
        try
        {
            var booking = Reservation.Create(slot, a.Id, a.DisplayName, now);
            booking.AddParticipant(b.Id, b.DisplayName, slot.Capacity, now);
            slot.Reserve(2);
            db.Reservations.Add(booking);
            await db.SaveChangesAsync();
            var id = booking.Id;
            db.ChangeTracker.Clear(); // 强制从数据库反序列化参与者，避免读到刚才的对象
            var repo = new ReservationRepository(db);
            executed = null;
            var found = await repo.ListByUserAsync(b.Id);
            Console.WriteLine($"Participant query returned {found.Count} row(s)");
            if (executed != null)
            {
                foreach (var line in executed.Split('\n').Where(x => x.Contains("OPENJSON", StringComparison.OrdinalIgnoreCase)))
                    Console.WriteLine("SQL: " + line.Trim());
            }
            Check(found.Count == 1 && found[0].Id == id && found[0].RequesterId == a.Id &&
                  found[0].Participants.Count == 2 && found[0].IsParticipant(b.Id), "非发起人查询或 JSON 回读失败");
            Check(executed?.Contains("OPENJSON", StringComparison.OrdinalIgnoreCase) == true
               && executed.Contains("userId", StringComparison.OrdinalIgnoreCase), "未捕获按 userId 查询的 OPENJSON 命令，请核查 EF SQL");
            Console.WriteLine("PASS: ListByUserAsync / OPENJSON / userId");
            Check((await repo.ListByUserAsync(a.Id)).Single().Id == id, "发起人查询失败");
            Check((await repo.ListByUserAsync(c.Id)).Count == 0, "无关用户误命中");
            Check(await repo.HasActiveSeatAsync(slotId, b.Id) && !await repo.HasActiveSeatAsync(slotId, c.Id),
                "有效占位判断异常");
            Console.WriteLine("PASS: requester=1, participant=1, unrelated=0, active seat checks");
        }
        finally
        {
            await tx.RollbackAsync();
        }
    }
    db.ChangeTracker.Clear();
    Check(!await db.Reservations.AnyAsync() && (await db.VenueSlots.SingleAsync(s => s.Id == slotId)).OccupiedCount == 0,
        "回滚后的预约数或占位数异常");
    Console.WriteLine("PASS: rollback / 0 reservations / 0 occupied seats");
}
