using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SM.Application.Services;
using SM.Domain.Abstractions;
using SM.Domain.Entities;
using SM.Infrastructure.Persistence;
using SM.Infrastructure.Persistence.Repositories;
using Xunit;
using Xunit.Abstractions;

namespace SM.Application.Tests;

// 每个用例都有自己的内存库，固定预约、时间和操作对象，只换操作人。
public sealed class D7OwnershipTests
{
    private readonly ITestOutputHelper output;
    public D7OwnershipTests(ITestOutputHelper output) => this.output = output;

    [Fact]
    public Task Owner_can_remove_user3_and_release_one_seat() =>
        CheckRemoval("user1", true);

    [Fact]
    public Task Participant_can_view_but_cannot_remove_user3() =>
        CheckRemoval("user2", false);

    private async Task CheckRemoval(string actor, bool allowed)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var clock = new TestClock();
        var venue = new Venue("体育馆1号场", "篮球", "体育馆一层", clock.Now);
        db.Venues.Add(venue);
        await db.SaveChangesAsync();
        var start = new DateTime(2026, 12, 31, 8, 0, 0);
        var slot = new VenueSlot(venue.Id, start, start.AddHours(1), 3);
        db.VenueSlots.Add(slot);
        await db.SaveChangesAsync();

        var service = new ReservationService(
            new ReservationRepository(db), new VenueSlotRepository(db),
            new VenueRepository(db), new BookingRestrictionRepository(db),
            new ViolationRecordRepository(db), new AuditLogRepository(db),
            new SwapRequestRepository(db), new TestDirectory(), new UnitOfWork(db), clock);
        var created = await service.CreateAsync(slot.Id, "user1", "测试用户1",
            new[] { "user2@campus.local", "user3@campus.local" });
        Assert.True(created.IsSuccess, created.Error);
        var id = created.Data!.Id;
        db.ChangeTracker.Clear();
        var view = await service.GetAsync(id, actor, isAdmin: false);
        Assert.True(view.IsSuccess, view.Error);
        var before = await db.Reservations.Include(r => r.VenueSlot).SingleAsync(r => r.Id == id);
        var originalStatus = before.Status;
        Assert.Equal("user1", before.RequesterId);
        Assert.Equal(new[] { "user1", "user2", "user3" }, Ids(before));
        Assert.Equal(3, before.VenueSlot.OccupiedCount);
        output.WriteLine($"Actor={actor}; target=user3; view=allowed; before: members=3, occupied=3");

        var result = await service.RemoveParticipantAsync(id, actor, "user3");
        Assert.Equal(allowed, result.IsSuccess);
        if (!allowed) Assert.Equal("仅预约发起人可以移除参与者。", result.Error);

        // 重新加载，确认本次调用后实际保存的名单和占位数。
        db.ChangeTracker.Clear();
        var after = await db.Reservations.Include(r => r.VenueSlot).SingleAsync(r => r.Id == id);
        var expected = allowed ? new[] { "user1", "user2" } : new[] { "user1", "user2", "user3" };
        Assert.Equal(expected, Ids(after));
        Assert.Equal(expected.Length, after.VenueSlot.OccupiedCount);
        Assert.Equal(originalStatus, after.Status);
        Assert.Equal("user1", after.RequesterId);
        output.WriteLine($"After: allowed={result.IsSuccess}; members={string.Join(",", Ids(after))}; occupied={after.VenueSlot.OccupiedCount}");
    }

    private static string[] Ids(Reservation r) =>
        r.Participants.Select(p => p.UserId).OrderBy(s => s).ToArray();

    private sealed class TestClock : IClock
    {
        public DateTime Now => new(2026, 12, 30, 15, 26, 0);
    }

    private sealed class TestDirectory : IUserDirectory
    {
        private readonly UserInfo[] users = Enumerable.Range(1, 3)
            .Select(n => new UserInfo($"user{n}", $"user{n}@campus.local", $"测试用户{n}", $"user{n}@campus.local"))
            .ToArray();
        public Task<UserInfo?> FindByIdAsync(string userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(users.FirstOrDefault(u => u.Id == userId));
        public Task<UserInfo?> FindByUserNameOrEmailAsync(string input, CancellationToken cancellationToken = default) =>
            Task.FromResult(users.FirstOrDefault(u => u.UserName == input || u.Email == input));
        public Task<IReadOnlyList<UserInfo>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
