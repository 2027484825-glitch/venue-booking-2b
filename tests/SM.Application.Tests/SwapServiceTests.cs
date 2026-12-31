using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SM.Application.Services;
using SM.Domain.Abstractions;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Infrastructure.Persistence;
using SM.Infrastructure.Persistence.Repositories;

namespace SM.Application.Tests;

public sealed class SwapServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 31, 10, 0, 0, DateTimeKind.Local);

    [Fact]
    public async Task Confirm_Swaps_Slots_And_Marks_Request_Effective()
    {
        using var db = CreateDb();
        var clock = new FakeClock(Now);
        var pair = await SeedApprovedPairAsync(db, sourceCapacity: 2, targetCapacity: 2);
        var service = BuildService(db, clock);

        var created = await service.CreateAsync(pair.Source.Id, pair.Target.Id, "u1");
        Assert.True(created.IsSuccess, created.Error);

        var confirmed = await service.ConfirmAsync(created.Data!.Id, "u2");

        Assert.True(confirmed.IsSuccess, confirmed.Error);
        Assert.Equal(SwapRequestStatus.Effective, confirmed.Data!.Status);

        var sourceAfter = await new ReservationRepository(db).GetByIdAsync(pair.Source.Id);
        var targetAfter = await new ReservationRepository(db).GetByIdAsync(pair.Target.Id);
        Assert.Equal(pair.TargetSlotId, sourceAfter!.VenueSlotId);
        Assert.Equal(pair.SourceSlotId, targetAfter!.VenueSlotId);
    }

    [Fact]
    public async Task Confirm_Rejects_Actor_Who_Is_Not_Target_Owner()
    {
        using var db = CreateDb();
        var clock = new FakeClock(Now);
        var pair = await SeedApprovedPairAsync(db, sourceCapacity: 2, targetCapacity: 2);
        var service = BuildService(db, clock);

        var created = await service.CreateAsync(pair.Source.Id, pair.Target.Id, "u1");
        Assert.True(created.IsSuccess, created.Error);

        var confirmed = await service.ConfirmAsync(created.Data!.Id, "u3");

        Assert.False(confirmed.IsSuccess);
        Assert.Contains("目标预约发起人", confirmed.Error);
        var request = await new SwapRequestRepository(db).GetByIdAsync(created.Data.Id);
        Assert.Equal(SwapRequestStatus.PendingTarget, request!.Status);
    }

    [Fact]
    public async Task Confirm_Rejects_When_Target_Slot_Cannot_Hold_Source_Participants()
    {
        using var db = CreateDb();
        var clock = new FakeClock(Now);
        var pair = await SeedApprovedPairAsync(db, sourceCapacity: 2, targetCapacity: 1);
        var service = BuildService(db, clock);

        var created = await service.CreateAsync(pair.Source.Id, pair.Target.Id, "u1");
        Assert.True(created.IsSuccess, created.Error);

        var confirmed = await service.ConfirmAsync(created.Data!.Id, "u2");

        Assert.False(confirmed.IsSuccess);
        Assert.Contains("目标时段无法容纳己方人数", confirmed.Error);
        var sourceAfter = await new ReservationRepository(db).GetByIdAsync(pair.Source.Id);
        var targetAfter = await new ReservationRepository(db).GetByIdAsync(pair.Target.Id);
        Assert.Equal(pair.SourceSlotId, sourceAfter!.VenueSlotId);
        Assert.Equal(pair.TargetSlotId, targetAfter!.VenueSlotId);
    }

    private static SwapService BuildService(ApplicationDbContext db, FakeClock clock) =>
        new(
            new SwapRequestRepository(db),
            new ReservationRepository(db),
            new AuditLogRepository(db),
            new UnitOfWork(db),
            clock);

    private static async Task<ApprovedPair> SeedApprovedPairAsync(
        ApplicationDbContext db,
        int sourceCapacity,
        int targetCapacity)
    {
        var sourceVenue = new Venue("源场地", "篮球", "一号馆", Now);
        var targetVenue = new Venue("目标场地", "羽毛球", "二号馆", Now);
        db.Venues.AddRange(sourceVenue, targetVenue);
        await db.SaveChangesAsync();

        var sourceSlot = new VenueSlot(sourceVenue.Id, Now.AddDays(1), Now.AddDays(1).AddHours(1), sourceCapacity);
        var targetSlot = new VenueSlot(targetVenue.Id, Now.AddDays(1), Now.AddDays(1).AddHours(1), targetCapacity);
        db.VenueSlots.AddRange(sourceSlot, targetSlot);
        await db.SaveChangesAsync();

        var source = Reservation.Create(sourceSlot, "u1", "用户1", Now);
        sourceSlot.Reserve(1);
        source.AddParticipant("u1-guest", "源预约成员", sourceCapacity, Now);
        sourceSlot.Reserve(1);
        source.Approve(Now);

        var target = Reservation.Create(targetSlot, "u2", "用户2", Now);
        targetSlot.Reserve(1);
        target.Approve(Now);

        db.Reservations.AddRange(source, target);
        await db.SaveChangesAsync();
        return new ApprovedPair(source, target, sourceSlot.Id, targetSlot.Id);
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

    private sealed record ApprovedPair(
        Reservation Source,
        Reservation Target,
        int SourceSlotId,
        int TargetSlotId);

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateTime now) => Now = now;

        public DateTime Now { get; }
    }
}
