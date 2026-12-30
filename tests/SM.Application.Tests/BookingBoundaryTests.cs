using Microsoft.EntityFrameworkCore;
using SM.Application.Services;
using SM.Domain.Abstractions;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Infrastructure.Persistence;
using SM.Infrastructure.Persistence.Repositories;
using Xunit;

namespace SM.Application.Tests;

public partial class ReservationServiceTests
{
    private static FakeUserDirectory Guests() => new()
    {
        ["c"] = new UserInfo("c", "guest", "同伴", "guest@example.test"),
        ["d"] = new UserInfo("d", "other", "同伴乙", "other@example.test")
    };

    // R1-11, R2-09: a failed attempt must not consume a seat in the tracked slot.
    [Theory]
    [InlineData("guest", "已满")]
    [InlineData("missing", "未找到")]
    public async Task FailedGroupBooking_LeavesLastSeatAvailable(string input, string error)
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 3);
        var service = BuildService(db, new FakeClock(Now), Guests());
        Assert.True((await service.CreateAsync(slot.Id, "a", "甲", ["other"])).IsSuccess);
        var failed = await service.CreateAsync(slot.Id, "b", "乙", [input]);
        Assert.False(failed.IsSuccess);
        Assert.Contains(error, failed.Error);
        Assert.Equal(2, slot.OccupiedCount);
        Assert.True((await service.CreateAsync(slot.Id, "b", "乙", [])).IsSuccess);
        db.ChangeTracker.Clear();
        Assert.Equal(3, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        Assert.Equal(2, await db.Reservations.CountAsync());
    }

    [Fact]
    public async Task AddingToFullSharedSlot_DoesNotChangeRoster()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 2);
        var service = BuildService(db, new FakeClock(Now), Guests());
        var a = await service.CreateAsync(slot.Id, "a", "甲", []);
        var b = await service.CreateAsync(slot.Id, "b", "乙", []);
        var result = await service.AddParticipantAsync(a.Data!.Id, "a", "guest");
        Assert.False(result.IsSuccess);
        Assert.Contains("已满", result.Error);
        Assert.Single((await db.Reservations.FindAsync(a.Data.Id))!.Participants);
        Assert.True((await service.RejectAsync(b.Data!.Id, "admin", "释放席位")).IsSuccess);
        Assert.True((await service.AddParticipantAsync(a.Data.Id, "a", "guest")).IsSuccess);
        Assert.Equal(2, slot.OccupiedCount);
    }

    [Fact]
    public async Task AliasAndUsername_AreOneSeat_EvenAcrossOrders()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 4);
        var service = BuildService(db, new FakeClock(Now), Guests());
        Assert.False((await service.CreateAsync(slot.Id, "a", "甲", ["guest","guest@example.test"])).IsSuccess);
        Assert.Equal(0, slot.OccupiedCount);
        var a = await service.CreateAsync(slot.Id, "a", "甲", ["guest"]);
        var b = await service.CreateAsync(slot.Id, "b", "乙", []);
        Assert.False((await service.CreateAsync(slot.Id, "c", "同伴", [])).IsSuccess);
        Assert.False((await service.AddParticipantAsync(b.Data!.Id, "b", "guest@example.test")).IsSuccess);
        Assert.False((await service.RemoveParticipantAsync(a.Data!.Id, "c", "c")).IsSuccess);
        Assert.False((await service.AddParticipantAsync(a.Data.Id, "c", "other")).IsSuccess);
        Assert.Equal(3, slot.OccupiedCount);
        Assert.True((await service.RemoveParticipantAsync(a.Data.Id, "a", "c")).IsSuccess);
        Assert.True((await service.AddParticipantAsync(b.Data.Id, "b", "guest")).IsSuccess);
        Assert.Equal(3, slot.OccupiedCount);
    }

    [Theory]
    [InlineData(7201, true, 0)]
    [InlineData(7200, true, 0)]
    [InlineData(7199, true, 1)]
    [InlineData(7140, true, 1)]
    [InlineData(0, false, 0)]
    public async Task Cancellation_UsesExactStartBoundary_AndReleasesOnlyOnce(int seconds, bool allowed, int violations)
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 3);
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock, Guests());
        var created = await service.CreateAsync(slot.Id, "a", "甲", ["guest"]);
        var id = created.Data!.Id;
        Assert.True((await service.ApproveAsync(id, "admin")).IsSuccess);
        Assert.Equal(2, slot.OccupiedCount);
        clock.Now = SlotStart.AddSeconds(-seconds);
        Assert.False((await service.CancelAsync(id, "c")).IsSuccess);
        Assert.Equal(allowed, (await service.CancelAsync(id, "a")).IsSuccess);
        Assert.False((await service.CancelAsync(id, "a")).IsSuccess);
        Assert.Equal(allowed ? 0 : 2, slot.OccupiedCount);
        Assert.Equal(violations, await db.ViolationRecords.CountAsync());
    }

    [Fact]
    public async Task BannedGuest_BlockedAtCreationAndAddition_UntilExactExpiry()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 4, SlotStart.AddDays(8));
        var restriction = new BookingRestriction("c");
        for (int i = 0; i < 3; i++) restriction.RecordViolation(Now.AddMinutes(i - 2));
        db.BookingRestrictions.Add(restriction);
        await db.SaveChangesAsync();
        var clock = new FakeClock(Now.AddDays(7).AddSeconds(-1));
        var service = BuildService(db, clock, Guests());
        Assert.False((await service.CreateAsync(slot.Id, "a", "甲", ["guest"])).IsSuccess);
        Assert.Equal(0, slot.OccupiedCount);
        var order = await service.CreateAsync(slot.Id, "a", "甲", []);
        Assert.False((await service.AddParticipantAsync(order.Data!.Id, "a", "guest")).IsSuccess);
        clock.Now = Now.AddDays(7);
        Assert.True((await service.AddParticipantAsync(order.Data.Id, "a", "guest")).IsSuccess);
        Assert.Equal(0, restriction.ViolationCount);
        Assert.Equal(2, slot.OccupiedCount);
    }
}
