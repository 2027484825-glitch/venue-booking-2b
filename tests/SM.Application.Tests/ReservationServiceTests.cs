using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SM.Application.Common;
using SM.Application.Interfaces;
using SM.Application.Services;
using SM.Domain.Abstractions;
using SM.Domain.Entities;
using SM.Domain.Repositories;
using SM.Infrastructure.Persistence;
using SM.Infrastructure.Persistence.Repositories;
using Xunit;

namespace SM.Application.Tests;

public partial class ReservationServiceTests
{
    private static readonly DateTime Now = new(2030, 1, 1, 9, 0, 0);
    private static readonly DateTime SlotStart = new(2030, 1, 1, 18, 0, 0);

    [Fact]
    public async Task Create_Reservation_Respects_Capacity()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, capacity: 1);
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock);

        var first = await service.CreateAsync(slot.Id, "u1", "用户1", Array.Empty<string>());
        var second = await service.CreateAsync(slot.Id, "u2", "用户2", Array.Empty<string>());

        Assert.True(first.IsSuccess, first.Error);
        Assert.False(second.IsSuccess);
        Assert.Contains("已满", second.Error);
    }

    [Fact]
    public async Task Cancel_Free_Before_Two_Hours_And_Violation_Inside_Two_Hours()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, capacity: 3);
        var clock = new FakeClock(SlotStart.AddHours(-3));
        var service = BuildService(db, clock);

        var created = await service.CreateAsync(slot.Id, "u1", "用户1", Array.Empty<string>());
        Assert.True(created.IsSuccess);
        var id = created.Data!.Id;

        clock.Now = SlotStart.AddHours(-2);
        var free = await service.CancelAsync(id, "u1");
        Assert.True(free.IsSuccess, free.Error);
        Assert.Contains("免费", free.Message);

        var slot2 = await SeedSlotAsync(db, capacity: 3, start: SlotStart.AddHours(2));
        clock.Now = SlotStart.AddHours(2).AddHours(-1).AddMinutes(-59);
        var created2 = await service.CreateAsync(slot2.Id, "u2", "用户2", Array.Empty<string>());
        Assert.True(created2.IsSuccess);
        var violation = await service.CancelAsync(created2.Data!.Id, "u2");
        Assert.True(violation.IsSuccess, violation.Error);
        Assert.Contains("违约", violation.Message);

        var restriction = await service.GetRestrictionAsync("u2");
        Assert.True(restriction.IsSuccess);
        Assert.Equal(1, restriction.Data!.ViolationCount);
    }

    [Fact]
    public async Task AddParticipant_Rejects_Duplicate_And_Remove_Self()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, capacity: 3);
        var clock = new FakeClock(Now);
        var users = new FakeUserDirectory
        {
            ["u2"] = new UserInfo("u2", "user2", "用户2", "user2@campus.local")
        };
        var service = BuildService(db, clock, users);

        var created = await service.CreateAsync(slot.Id, "u1", "用户1", Array.Empty<string>());
        Assert.True(created.IsSuccess);
        var id = created.Data!.Id;

        var added = await service.AddParticipantAsync(id, "u1", "user2");
        Assert.True(added.IsSuccess, added.Error);
        var duplicate = await service.AddParticipantAsync(id, "u1", "user2@campus.local");
        Assert.False(duplicate.IsSuccess);
        Assert.Contains("已在名单中", duplicate.Error);

        var selfRemove = await service.RemoveParticipantAsync(id, "u1", "u1");
        Assert.False(selfRemove.IsSuccess);
        Assert.Contains("发起人不能移除自己", selfRemove.Error);
    }

    [Fact]
    public async Task Third_Violation_Triggers_Ban()
    {
        using var db = CreateDb();
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock);

        for (var i = 0; i < 3; i++)
        {
            var slot = await SeedSlotAsync(db, capacity: 3, start: SlotStart.AddHours(i * 3));
            var created = await service.CreateAsync(slot.Id, "u1", "用户1", Array.Empty<string>());
            Assert.True(created.IsSuccess, created.Error);
            clock.Now = slot.StartTime.AddMinutes(-30);
            var cancelled = await service.CancelAsync(created.Data!.Id, "u1");
            Assert.True(cancelled.IsSuccess, cancelled.Error);
        }

        var restriction = await service.GetRestrictionAsync("u1");
        Assert.True(restriction.IsSuccess);
        Assert.Equal(3, restriction.Data!.ViolationCount);
        Assert.True(restriction.Data.IsBanned);

        var blockedSlot = await SeedSlotAsync(db, capacity: 3, start: SlotStart.AddDays(2));
        var blocked = await service.CreateAsync(blockedSlot.Id, "u1", "用户1", Array.Empty<string>());
        Assert.False(blocked.IsSuccess);
        Assert.Contains("禁约", blocked.Error);
    }

    private static ReservationService BuildService(
        ApplicationDbContext db,
        FakeClock clock,
        FakeUserDirectory? users = null)
    {
        return new ReservationService(
            new ReservationRepository(db),
            new VenueSlotRepository(db),
            new VenueRepository(db),
            new BookingRestrictionRepository(db),
            new ViolationRecordRepository(db),
            new AuditLogRepository(db),
            new SwapRequestRepository(db),
            users ?? new FakeUserDirectory(),
            new UnitOfWork(db),
            clock);
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var db = new ApplicationDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }

    private static async Task<VenueSlot> SeedSlotAsync(
        ApplicationDbContext db,
        int capacity,
        DateTime? start = null)
    {
        var venue = new Venue("测试场地" + Guid.NewGuid().ToString("N")[..6], "篮球", "体育馆", Now);
        db.Venues.Add(venue);
        await db.SaveChangesAsync();
        var slotStart = start ?? SlotStart;
        var slot = new VenueSlot(venue.Id, slotStart, slotStart.AddHours(1), capacity);
        db.VenueSlots.Add(slot);
        await db.SaveChangesAsync();
        return slot;
    }

    private sealed class FakeClock : IClock
    {
        public DateTime Now { get; set; }

        public FakeClock(DateTime now)
        {
            Now = now;
        }
    }

    private sealed class FakeUserDirectory : Dictionary<string, UserInfo>, IUserDirectory
    {
        public Task<UserInfo?> FindByIdAsync(string userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(TryGetValue(userId, out var user) ? user : null);

        public Task<UserInfo?> FindByUserNameOrEmailAsync(string input, CancellationToken cancellationToken = default)
        {
            var user = Values.FirstOrDefault(u =>
                string.Equals(u.UserName, input, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(u.Email, input, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(user);
        }

        public Task<IReadOnlyList<UserInfo>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UserInfo>>(Values.ToList());
    }
}
