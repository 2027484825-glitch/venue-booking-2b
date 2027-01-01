using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Enums;
using Xunit;

namespace SM.Application.Tests;

public partial class ReservationServiceTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Capacity_RejectsNextOrder_AndRejectingAnOrderReopensExactlyOneSeat(int capacity)
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, capacity);
        var service = BuildService(db, new FakeClock(Now));
        for (int i = 0; i < capacity; i++)
        {
            var order = await service.CreateAsync(slot.Id, $"u{i}", "发起人", []);
            Assert.True(order.IsSuccess, order.Error);
            Assert.Equal(i + 1, slot.OccupiedCount);
        }

        var extra = await service.CreateAsync(slot.Id, "extra", "后来者", []);
        Assert.Contains("已满", extra.Error);
        Assert.Equal(capacity, await db.Reservations.CountAsync());
        var id = await db.Reservations.MinAsync(r => r.Id);
        Assert.True((await service.RejectAsync(id, "admin", "退回")).IsSuccess);
        Assert.Equal(1, slot.Remaining);
        Assert.False((await service.CancelAsync(id, "u0")).IsSuccess);
        Assert.True((await service.CreateAsync(slot.Id, "extra", "后来者", [])).IsSuccess);
        db.ChangeTracker.Clear();
        Assert.Equal(capacity, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        Assert.Empty(db.ViolationRecords);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(23)]
    public async Task AdjacentSlots_SameVenue_IndependentBookings(int hour)
    {
        using var db = CreateDb();
        var first = await SeedSlotAsync(db, 2, Now.Date.AddHours(hour));
        var second = new VenueSlot(first.VenueId, first.EndTime, first.EndTime.AddHours(1), 2);
        db.VenueSlots.Add(second);
        await db.SaveChangesAsync();
        var service = BuildService(db, new FakeClock(Now));
        Assert.True((await service.CreateAsync(first.Id, "a", "甲", [])).IsSuccess);
        Assert.True((await service.CreateAsync(second.Id, "a", "甲", [])).IsSuccess);
        Assert.False((await service.CreateAsync(first.Id, "a", "甲", [])).IsSuccess);
        Assert.Equal(2, await db.Reservations.CountAsync());
        Assert.All(new[] { first, second }, s => Assert.Equal(1, s.OccupiedCount));
    }

    [Fact]
    public async Task Roster_VisibilityAndOwnership_FollowRemovalAndRejoining()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 3);
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock, Guests());
        var created = await service.CreateAsync(slot.Id, "a", "甲", ["guest"]);
        var id = created.Data!.Id;
        db.ChangeTracker.Clear();
        Assert.Single((await service.ListMineAsync("c")).Data!);
        Assert.Empty((await service.ListMineAsync("d")).Data!);
        Assert.False((await service.GetAsync(id, "d", false)).IsSuccess);
        Assert.False((await service.CancelAsync(id, "c")).IsSuccess);
        Assert.False((await service.RemoveParticipantAsync(id, "c", "c")).IsSuccess);
        Assert.False((await service.RemoveParticipantAsync(id, "a", "d")).IsSuccess);
        Assert.Contains("未找到", (await service.AddParticipantAsync(id, "a", "missing")).Error);
        Assert.False((await service.AddParticipantAsync(id, "c", "other")).IsSuccess);
        Assert.Equal(2, (await db.VenueSlots.SingleAsync()).OccupiedCount);

        clock.Now = SlotStart.AddHours(-1);
        Assert.True((await service.RemoveParticipantAsync(id, "a", "c")).IsSuccess);
        db.ChangeTracker.Clear();
        Assert.Empty((await service.ListMineAsync("c")).Data!);
        Assert.False((await service.GetAsync(id, "c", false)).IsSuccess);
        Assert.Equal(1, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        Assert.True((await service.AddParticipantAsync(id, "a", "guest@example.test")).IsSuccess);
        db.ChangeTracker.Clear();
        Assert.Single((await service.ListMineAsync("c")).Data!);
        var roster = (await db.Reservations.SingleAsync()).Participants;
        Assert.Equal(2, roster.Count);
        Assert.Equal("a", Assert.Single(roster.Where(p => p.IsInitiator)).UserId);
        Assert.Empty(db.ViolationRecords);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(0, false)]
    [InlineData(60, true)]
    [InlineData(60, false)]
    public async Task Roster_FrozenFromStart_WithoutPartialChanges(int seconds, bool add)
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 3);
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock, Guests());
        var id = (await service.CreateAsync(slot.Id, "a", "甲", ["guest"])).Data!.Id;
        clock.Now = SlotStart.AddSeconds(seconds);
        var result = add ? await service.AddParticipantAsync(id, "a", "other")
                         : await service.RemoveParticipantAsync(id, "a", "c");
        Assert.False(result.IsSuccess);
        Assert.Contains("开场", result.Error);
        db.ChangeTracker.Clear();
        Assert.Equal(2, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        var roster = (await db.Reservations.SingleAsync()).Participants;
        Assert.Contains(roster, p => p.UserId == "c");
        Assert.Equal(2, roster.Count);
    }

    [Theory]
    [InlineData(7200, false, 0)]
    [InlineData(7199, false, 1)]
    [InlineData(7140, true, 1)]
    [InlineData(3600, false, 1)]
    [InlineData(1, true, 1)]
    public async Task CancelGroup_ChargesOnlyOwnerOnce_ReopensForNewGroup(int seconds, bool approve, int count)
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 2);
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock, Guests());
        var id = (await service.CreateAsync(slot.Id, "a", "甲", ["guest"])).Data!.Id;
        if (approve) Assert.True((await service.ApproveAsync(id, "admin")).IsSuccess);
        Assert.Equal(2, slot.OccupiedCount);
        clock.Now = SlotStart.AddSeconds(-seconds);
        Assert.True((await service.CancelAsync(id, "a")).IsSuccess);
        db.ChangeTracker.Clear();
        Assert.False((await service.CancelAsync(id, "a")).IsSuccess);
        Assert.False((await service.ApproveAsync(id, "admin")).IsSuccess);
        Assert.Equal(0, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        var order = await db.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Cancelled, order.Status);
        Assert.Equal(2, order.Participants.Count);
        Assert.Equal(count, (await service.GetRestrictionAsync("a")).Data!.ViolationCount);
        Assert.Equal(0, (await service.GetRestrictionAsync("c")).Data!.ViolationCount);
        var logs = await db.ViolationRecords.ToListAsync();
        Assert.Equal(count, logs.Count);
        Assert.All(logs, log =>
        {
            Assert.Equal("a", log.UserId);
            Assert.Equal(id, log.ReservationId);
            Assert.Equal(clock.Now, log.OccurredAt);
        });
        Assert.True((await service.CreateAsync(slot.Id, "b", "乙", ["guest"])).IsSuccess);
        Assert.Equal(2, (await db.VenueSlots.SingleAsync()).OccupiedCount);
    }

    [Fact]
    public async Task ForceCancel_RequiresReason_ReleasesRosterAndAuditsWithoutPenalty()
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 2);
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock, Guests());
        var id = (await service.CreateAsync(slot.Id, "a", "甲", ["guest"])).Data!.Id;
        clock.Now = SlotStart.AddHours(-1);
        Assert.False((await service.ForceCancelAsync(id, "admin", " ")).IsSuccess);
        Assert.Equal(2, slot.OccupiedCount);
        Assert.True((await service.ForceCancelAsync(id, "admin", "场地维修")).IsSuccess);
        Assert.False((await service.ForceCancelAsync(id, "admin", "重试")).IsSuccess);
        db.ChangeTracker.Clear();
        Assert.Equal(0, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        Assert.Empty(db.ViolationRecords);
        var audit = await db.AuditLogs.SingleAsync();
        Assert.Equal(("admin", "ForceCancelReservation", id, "场地维修", clock.Now),
            (audit.ActorId, audit.Action, audit.EntityId, audit.Reason, audit.CreatedAt));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public async Task Complete_AtEndOnly_ReleasesOnceAndKeepsHistory(int seconds, bool allowed)
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 3);
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock, Guests());
        var id = (await service.CreateAsync(slot.Id, "a", "甲", ["guest"])).Data!.Id;
        Assert.True((await service.ApproveAsync(id, "admin")).IsSuccess);
        clock.Now = slot.EndTime.AddSeconds(seconds);
        Assert.Equal(allowed, (await service.CompleteAsync(id, "admin")).IsSuccess);
        Assert.False((await service.CompleteAsync(id, "admin")).IsSuccess);
        Assert.False((await service.CancelAsync(id, "a")).IsSuccess);
        db.ChangeTracker.Clear();
        Assert.Equal(allowed ? 0 : 2, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        var order = await db.Reservations.SingleAsync();
        Assert.Equal(allowed ? ReservationStatus.Completed : ReservationStatus.Approved, order.Status);
        Assert.Equal(2, order.Participants.Count);
        Assert.Empty(db.ViolationRecords);
        Assert.Equal(allowed ? 1 : 0, await db.AuditLogs.CountAsync(a => a.Action == "CompleteReservation"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task DuplicateInitialRoster_DoesNotCreateAnOrder(int existingOrders)
    {
        using var db = CreateDb();
        var slot = await SeedSlotAsync(db, 3);
        var service = BuildService(db, new FakeClock(Now), Guests());
        if (existingOrders == 1)
            Assert.True((await service.CreateAsync(slot.Id, "b", "乙", ["other"])).IsSuccess);
        var occupied = slot.OccupiedCount;
        var result = await service.CreateAsync(slot.Id, "a", "甲", ["guest", " GUEST "]);
        Assert.False(result.IsSuccess);
        Assert.Contains("重复", result.Error);
        db.ChangeTracker.Clear();
        Assert.Equal(occupied, (await db.VenueSlots.SingleAsync()).OccupiedCount);
        Assert.Equal(existingOrders, await db.Reservations.CountAsync());
    }

    [Fact]
    public async Task CancellationCounter_AccumulatesAcrossOrders_NotAcrossPeople()
    {
        using var db = CreateDb();
        var clock = new FakeClock(Now);
        var service = BuildService(db, clock, Guests());
        foreach (var (day, minutes, expected) in new[] { (0, 119, 1), (1, 120, 1), (2, 119, 2) })
        {
            var slot = await SeedSlotAsync(db, 2, SlotStart.AddDays(day));
            clock.Now = slot.StartTime.AddHours(-3);
            var order = await service.CreateAsync(slot.Id, "a", "甲", ["guest"]);
            clock.Now = slot.StartTime.AddMinutes(-minutes);
            Assert.True((await service.CancelAsync(order.Data!.Id, "a")).IsSuccess);
            db.ChangeTracker.Clear();
            Assert.Equal(expected, await db.ViolationRecords.CountAsync());
            Assert.Equal(expected, (await service.GetRestrictionAsync("a")).Data!.ViolationCount);
            Assert.Equal(0, (await service.GetRestrictionAsync("c")).Data!.ViolationCount);
        }
    }
}
