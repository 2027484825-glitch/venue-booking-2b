using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SM.Application.Common;
using SM.Application.DTOs;
using SM.Application.Services;
using SM.Domain.Abstractions;
using SM.Domain.Enums;
using SM.Domain.Repositories;
using SM.Infrastructure;
using SM.Infrastructure.Identity;
using SM.Infrastructure.Persistence;

Console.OutputEncoding = new System.Text.UTF8Encoding(false);
var name = $"Venue2B_D3_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}";
var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["ConnectionStrings:DefaultConnection"] = $@"Server=.\SQLEXPRESS;Database={name};Integrated Security=True;Encrypt=True;TrustServerCertificate=True",
    ["Database:UseInMemory"] = "false",
    ["Seed:Enabled"] = "true",
    ["Seed:AdminPassword"] = "A1!" + Guid.NewGuid().ToString("N") + "a",
    ["Seed:UserPassword"] = "B2!" + Guid.NewGuid().ToString("N") + "b"
});
var gate = new TwoWriterGate();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddIdentityInfrastructure();
// 保留项目的 SQL Server 配置，只有本验收程序创建的上下文附带同步点。
builder.Services.AddScoped(sp => new ApplicationDbContext(
    new DbContextOptionsBuilder<ApplicationDbContext>(sp.GetRequiredService<DbContextOptions<ApplicationDbContext>>())
        .AddInterceptors(gate).Options));
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<IClock, TestClock>();
await using var app = builder.Build();
Console.WriteLine($"Local SQL Server Express | {name} | EF Core {typeof(DbContext).Assembly.GetName().Version}");
await app.Services.InitializeDatabaseAsync(app.Configuration);

// 只用这个上下文回读数据库。每次业务操作另建作用域，不能靠已跟踪实体通过断言。
await using var audit = app.Services.CreateAsyncScope();
var db = audit.ServiceProvider.GetRequiredService<ApplicationDbContext>();
var repo = audit.ServiceProvider.GetRequiredService<IReservationRepository>();
Check(db.Database.IsSqlServer() && db.Database.GetDbConnection().Database == name, "验收库不匹配");
Check(!db.Database.HasPendingModelChanges() && !(await db.Database.GetPendingMigrationsAsync()).Any(),
    "模型、迁移和数据库不同步");
var indexes = await db.Database.SqlQueryRaw<int>("""
    SELECT COUNT(*) AS [Value] FROM sys.indexes i
    WHERE i.object_id=OBJECT_ID('dbo.VenueSlots') AND i.is_unique=1 AND i.is_disabled=0
      AND INDEX_COL('dbo.VenueSlots', i.index_id, 1)='VenueId'
      AND INDEX_COL('dbo.VenueSlots', i.index_id, 2)='StartTime'
      AND INDEX_COL('dbo.VenueSlots', i.index_id, 3) IS NULL
    """).SingleAsync();
Check(indexes == 1 && await db.VenueSlots.CountAsync() == 294, "场地时段唯一索引或种子异常");
var participantTables = await db.Database.SqlQueryRaw<int>(
    "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE name IN ('Participant','Participants')").SingleAsync();
Check(participantTables == 0, "存在独立参与者表");
Console.WriteLine("PASS schema: no Participant or Participants table");
Console.WriteLine("PASS migration: model matches snapshot, no pending migrations, unique (VenueId, StartTime), 294 slots");

var users = await db.Users.AsNoTracking().ToDictionaryAsync(u => u.UserName!);
ApplicationUser User(int n) => users[$"user{n}@campus.local"];
var a = User(1);
var b = User(2);
var c = User(3);
var d = User(4);
var start = DateTime.Today.AddDays(1).AddHours(10);
var early = start.AddHours(-3);
async Task<int> Slot(int capacity, int offset) => await db.VenueSlots
    .Where(s => s.Capacity == capacity && s.StartTime == start.AddHours(offset))
    .Select(s => s.Id).SingleAsync();

async Task<T> Run<T>(DateTime now, Func<ReservationService, Task<T>> action)
{
    await using var scope = app.Services.CreateAsyncScope();
    ((TestClock)scope.ServiceProvider.GetRequiredService<IClock>()).Now = now;
    return await action(scope.ServiceProvider.GetRequiredService<ReservationService>());
}

Task<ServiceResult<ReservationDto>> Book(int slot, ApplicationUser owner, params string[] guests) =>
    Run(early, service => service.CreateAsync(slot, owner.Id, owner.DisplayName, guests));

async Task CheckOrder(int id, int occupied, ReservationStatus status, params string[] ids)
{
    var r = await db.Reservations.AsNoTracking().Include(r => r.VenueSlot).SingleAsync(r => r.Id == id);
    Check(r.Status == status && r.VenueSlot.OccupiedCount == occupied &&
          r.Participants.Count == ids.Length && r.Participants.Select(p => p.UserId).ToHashSet().SetEquals(ids) &&
          r.Participants.Single(p => p.IsInitiator).UserId == r.RequesterId, $"预约 {id} 状态、占位或 JSON 名单不符");
}

var pending = ReservationStatus.PendingReview;
var shared = await Slot(3, 0);
var order = await Book(shared, a, b.UserName!, c.UserName!);
Check(order.IsSuccess, order.Error);
var id = order.Data!.Id;
await CheckOrder(id, 3, pending, a.Id, b.Id, c.Id);
Reject(await Book(shared, d), "已满");
Reject(await Book(shared, b), "已有占位");
Reject(await Run(early, s => s.CancelAsync(id, b.Id)), "仅预约发起人");
Reject(await Run(early, s => s.RemoveParticipantAsync(id, b.Id, c.Id)), "仅预约发起人");
await CheckOrder(id, 3, pending, a.Id, b.Id, c.Id);
Check(await db.Reservations.CountAsync(r => r.VenueSlotId == shared) == 1, "拒绝后出现多余预约");
Console.WriteLine("PASS R1: 3/3 incl. owner, full and duplicate rejected, unauthorized cancel/remove unchanged");

var removed = await Run(early, s => s.RemoveParticipantAsync(id, a.Id, c.Id));
Check(removed.IsSuccess, removed.Error);
await CheckOrder(id, 2, pending, a.Id, b.Id);
Check((await repo.ListByUserAsync(c.Id)).Count == 0 && !await repo.HasActiveSeatAsync(shared, c.Id),
    "已移除用户仍被查到");
Reject(await Run(early, s => s.AddParticipantAsync(id, a.Id, b.UserName!)), "已在名单");
var added = await Run(early, s => s.AddParticipantAsync(id, a.Id, c.UserName!));
Check(added.IsSuccess, added.Error);
await CheckOrder(id, 3, pending, a.Id, b.Id, c.Id);
Check((await repo.ListByUserAsync(c.Id)).Single().Id == id &&
      (await repo.ListAllAsync(pending, userId: c.Id)).Single().Id == id &&
      (await repo.ListByUserAsync(d.Id)).Count == 0 && !db.ChangeTracker.Entries().Any(),
    "参与者或后台查询异常，或只读列表仍在跟踪实体");
Console.WriteLine("PASS R2: JSON members and seats 3 -> 2 -> 3; duplicate rejected; both read-only lists untracked");

var free = await Run(start.AddHours(-2), s => s.CancelAsync(id, a.Id));
Check(free.IsSuccess && !await db.ViolationRecords.AnyAsync() && !await repo.HasActiveSeatAsync(shared, b.Id),
    "提前两小时取消异常");
await CheckOrder(id, 0, ReservationStatus.Cancelled, a.Id, b.Id, c.Id);
var next = await Run(start.AddHours(-2), s => s.CreateAsync(shared, a.Id, a.DisplayName, Array.Empty<string>()));
Check(next.IsSuccess, next.Error);
var nextId = next.Data!.Id;
await CheckOrder(nextId, 1, pending, a.Id);
var lateTime = start.AddMinutes(-119);
var late = await Run(lateTime, s => s.CancelAsync(nextId, a.Id));
Check(late.IsSuccess, late.Error);
Reject(await Run(lateTime, s => s.CancelAsync(nextId, a.Id)), "不能取消");
await CheckOrder(nextId, 0, ReservationStatus.Cancelled, a.Id);
var violation = await db.ViolationRecords.AsNoTracking().SingleAsync();
Check(violation.UserId == a.Id && violation.ReservationId == nextId && violation.OccurredAt == lateTime &&
      await db.BookingRestrictions.Where(x => x.UserId == a.Id).Select(x => x.ViolationCount).SingleAsync() == 1,
    "违约明细或累计次数不匹配");
Console.WriteLine("PASS R3: 120 min free, seats 3 -> 0; rebooked; 119 min 1 violation, repeated cancel rejected, seats 0");

var started = await Book(await Slot(3, 1), b);
Check(started.IsSuccess, started.Error);
var expectedOrder = new[] { started.Data!.Id, id };
Check((await repo.ListByUserAsync(b.Id)).Select(r => r.Id).SequenceEqual(expectedOrder) &&
      (await repo.ListAllAsync(userId: b.Id)).Select(r => r.Id).SequenceEqual(expectedOrder),
    "同一创建时间的两笔预约排序不一致");
Console.WriteLine("PASS list order: tied timestamps sorted by descending ID in both lists");
Reject(await Run(start.AddHours(1), s => s.CancelAsync(started.Data!.Id, b.Id)), "已开场");
await CheckOrder(started.Data!.Id, 1, pending, b.Id);
Console.WriteLine("PASS R3: cancellation at start rejected; 1 seat retained");

var single = await Slot(1, 2);
var roster = await Book(await Slot(3, 3), a, b.UserName!);
Check(roster.IsSuccess, roster.Error);
var rosterId = roster.Data!.Id;
await CheckOrder(rosterId, 2, pending, a.Id, b.Id);
gate.Arm();
var pair = await Task.WhenAll(Book(single, c), Book(single, d));
Console.WriteLine($"Race: arrivals={gate.Arrivals}, successes={pair.Count(r => r.IsSuccess)}");
Check(gate.Arrivals == 2 && pair.Count(x => x.IsSuccess) == 1, "两次写入必须都到达保存点且只有一次成功");
Reject(pair.Single(x => !x.IsSuccess), "刷新后重试");
var winner = pair[0].IsSuccess ? c : d;
var winnerId = pair.Single(x => x.IsSuccess).Data!.Id;
await CheckOrder(winnerId, 1, pending, winner.Id);
Check(await db.Reservations.Where(r => r.VenueSlotId == single).Select(r => r.Id).SingleAsync() == winnerId,
    "冲突事务留下多余预约");
Console.WriteLine("PASS race: 2 independent transactions, 1 success, 1 conflict, 1 order, 1 member, occupied 1/1");

// 同一发起人的两个操作同时为同一笔预约添加不同的第三人。
gate.Arm();
var edits = await Task.WhenAll(
    Run(early, s => s.AddParticipantAsync(rosterId, a.Id, c.UserName!)),
    Run(early, s => s.AddParticipantAsync(rosterId, a.Id, d.UserName!)));
Check(gate.Arrivals == 2 && edits.Count(x => x.IsSuccess) == 1, "并发加人成功次数异常");
Reject(edits.Single(x => !x.IsSuccess), "刷新后重试");
var guest = edits[0].IsSuccess ? c : d;
await CheckOrder(rosterId, 3, pending, a.Id, b.Id, guest.Id);
Console.WriteLine("PASS JSON race: 2 writers, 1 success, 1 conflict, original 2 + winning guest, occupied 3/3");
Console.WriteLine("PASS D3 SQL Server checks");

static void Reject(ServiceResult result, string reason) =>
    Check(!result.IsSuccess && result.Error?.Contains(reason) == true, $"预期拒绝含“{reason}”，实际为 {result.Error ?? result.Message}");

static void Check(bool condition, string? message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class TestClock : IClock
{
    public DateTime Now { get; set; }
}

// 两个独立请求完成校验后才放行 SQL 写入，让两边都持有最后一席的同一版本。
sealed class TwoWriterGate : SaveChangesInterceptor
{
    private TaskCompletionSource? _ready;
    private int _arrivals;
    public int Arrivals => _arrivals;
    public void Arm()
    {
        _arrivals = 0;
        _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (_ready is null) return result;
        if (Interlocked.Increment(ref _arrivals) == 2) _ready.TrySetResult();
        await _ready.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        return result;
    }
}
