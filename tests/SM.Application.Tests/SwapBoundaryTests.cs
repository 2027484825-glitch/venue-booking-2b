using Microsoft.EntityFrameworkCore;
using SM.Application.Services;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Infrastructure.Persistence;
using SM.Infrastructure.Persistence.Repositories;
using Xunit;

namespace SM.Application.Tests;

public partial class ReservationServiceTests
{
    private static SwapService BuildSwaps(ApplicationDbContext db, FakeClock clock) =>
        new(new SwapRequestRepository(db), new ReservationRepository(db),
            new AuditLogRepository(db), new UnitOfWork(db), clock);

    [Theory]
    [InlineData("confirm", SwapRequestStatus.Effective)]
    [InlineData("full", SwapRequestStatus.PendingTarget)]
    [InlineData("started", SwapRequestStatus.PendingTarget)]
    [InlineData("reject", SwapRequestStatus.Rejected)]
    [InlineData("withdraw", SwapRequestStatus.Withdrawn)]
    [InlineData("cancel", SwapRequestStatus.Cancelled)]
    [InlineData("unauthorized", SwapRequestStatus.PendingTarget)]
    public async Task Swap_OnlyValidConfirmationMovesBothOrders(string action, SwapRequestStatus expected)
    {
        using var db = CreateDb();
        var x = await SeedSlotAsync(db, 3, SlotStart.AddHours(1));
        var y = await SeedSlotAsync(db, 2);
        var clock = new FakeClock(Now);
        var booking = BuildService(db, clock, Guests());
        var swap = BuildSwaps(db, clock);
        var a = (await booking.CreateAsync(x.Id, "a", "甲", ["guest"])).Data!.Id;
        var b = (await booking.CreateAsync(y.Id, "b", "乙", [])).Data!.Id;
        Assert.True((await booking.ApproveAsync(a, "admin")).IsSuccess);
        Assert.True((await booking.ApproveAsync(b, "admin")).IsSuccess);
        clock.Now = SlotStart;
        Assert.False((await swap.CreateAsync(a, b, "a")).IsSuccess);
        clock.Now = Now;
        var pending = await swap.CreateAsync(a, b, "a");
        Assert.True(pending.IsSuccess, pending.Error);
        var id = pending.Data!.Id;
        Assert.Equal(SwapRequestStatus.PendingTarget, pending.Data.Status);
        Assert.Null(pending.Data.TargetConfirmedAt);
        Assert.Equal((2, 1), (x.OccupiedCount, y.OccupiedCount));
        db.ChangeTracker.Clear();

        switch (action)
        {
            case "confirm":
                var confirmed = await swap.ConfirmAsync(id, "b");
                Assert.True(confirmed.IsSuccess, confirmed.Error);
                Assert.False((await swap.ConfirmAsync(id, "b")).IsSuccess);
                break;
            case "full":
                Assert.True((await booking.CreateAsync(y.Id, "d", "丁", [])).IsSuccess);
                Assert.Contains("无法容纳", (await swap.ConfirmAsync(id, "b")).Error);
                break;
            case "started":
                clock.Now = SlotStart;
                Assert.Contains("开场", (await swap.ConfirmAsync(id, "b")).Error);
                break;
            case "reject":
                Assert.True((await swap.RejectAsync(id, "b", "不方便")).IsSuccess);
                break;
            case "withdraw":
                Assert.True((await swap.WithdrawAsync(id, "a", "计划改变")).IsSuccess);
                break;
            case "cancel":
                Assert.True((await booking.CancelAsync(b, "b")).IsSuccess);
                Assert.False((await swap.ConfirmAsync(id, "b")).IsSuccess);
                break;
            case "unauthorized":
                Assert.False((await swap.ConfirmAsync(id, "c")).IsSuccess);
                Assert.False((await swap.RejectAsync(id, "c", null)).IsSuccess);
                break;
        }

        db.ChangeTracker.Clear();
        var moved = expected == SwapRequestStatus.Effective;
        var saved = await db.SwapRequests.SingleAsync();
        Assert.Equal(expected, saved.Status);
        Assert.Equal(moved, saved.TargetConfirmedAt.HasValue);
        Assert.Equal(moved ? y.Id : x.Id, (await db.Reservations.FindAsync(a))!.VenueSlotId);
        Assert.Equal(moved ? x.Id : y.Id, (await db.Reservations.FindAsync(b))!.VenueSlotId);
        Assert.Equal(moved ? 1 : 2, (await db.VenueSlots.FindAsync(x.Id))!.OccupiedCount);
        int remainingOnY = action switch { "confirm" or "full" => 2, "cancel" => 0, _ => 1 };
        Assert.Equal(remainingOnY, (await db.VenueSlots.FindAsync(y.Id))!.OccupiedCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Swap_IgnoresOnlySeatsLeavingTheDestination(bool guestLeavesOnOtherOrder)
    {
        using var db = CreateDb();
        var x = await SeedSlotAsync(db, 4);
        var y = await SeedSlotAsync(db, 4, SlotStart.AddHours(1));
        var clock = new FakeClock(Now);
        var booking = BuildService(db, clock, Guests());
        var swap = BuildSwaps(db, clock);
        var a = (await booking.CreateAsync(x.Id, "a", "甲", ["guest"])).Data!.Id;
        string[] companions = guestLeavesOnOtherOrder ? ["guest"] : [];
        var b = (await booking.CreateAsync(y.Id, "b", "乙", companions)).Data!.Id;
        if (!guestLeavesOnOtherOrder)
            Assert.True((await booking.CreateAsync(y.Id, "c", "同伴", [])).IsSuccess);
        Assert.True((await booking.ApproveAsync(a, "admin")).IsSuccess);
        Assert.True((await booking.ApproveAsync(b, "admin")).IsSuccess);
        var request = await swap.CreateAsync(a, b, "a");
        Assert.True(request.IsSuccess, request.Error);
        var result = await swap.ConfirmAsync(request.Data!.Id, "b");
        Assert.Equal(guestLeavesOnOtherOrder, result.IsSuccess);
        if (!guestLeavesOnOtherOrder) Assert.Contains("已有占位", result.Error);
        db.ChangeTracker.Clear();
        Assert.Equal(guestLeavesOnOtherOrder ? y.Id : x.Id, (await db.Reservations.FindAsync(a))!.VenueSlotId);
        Assert.All(await db.VenueSlots.ToListAsync(), slot => Assert.Equal(2, slot.OccupiedCount));
    }
}
