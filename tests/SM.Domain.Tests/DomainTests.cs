using SM.Domain.Common;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Domain.ValueObjects;
using Xunit;

namespace SM.Domain.Tests;

public class DomainTests
{
    private static readonly DateTime Now = new(2030, 1, 1, 9, 0, 0);
    private static readonly DateTime SlotStart = new(2030, 1, 1, 18, 0, 0);

    private static VenueSlot Slot(int venueId = 1, int capacity = 3, DateTime? start = null)
    {
        var s = start ?? SlotStart;
        return new VenueSlot(venueId, s, s.AddHours(1), capacity);
    }

    private static Reservation ReservationFor(VenueSlot slot, string requester = "u1")
    {
        var reservation = Reservation.Create(slot, requester, "用户1", Now);
        slot.Reserve(1);
        return reservation;
    }

    [Fact]
    public void VenueSlot_Must_Be_Exactly_One_Hour()
    {
        Assert.Throws<DomainException>(() =>
            new VenueSlot(1, SlotStart, SlotStart.AddMinutes(90), 1));
    }

    [Fact]
    public void VenueSlot_Reserve_Stops_At_Capacity()
    {
        var slot = Slot(capacity: 1);
        slot.Reserve(1);
        Assert.True(slot.IsFull);
        var ex = Assert.Throws<DomainException>(() => slot.Reserve(1));
        Assert.Contains("已满", ex.Message);
    }

    [Fact]
    public void TimeRange_Adjacent_Intervals_Do_Not_Overlap()
    {
        var a = new TimeRange(SlotStart, SlotStart.AddHours(1));
        var b = new TimeRange(SlotStart.AddHours(1), SlotStart.AddHours(2));
        Assert.False(a.Overlaps(b));
    }

    [Fact]
    public void Reservation_Create_Adds_Initiator_And_Pending_Status()
    {
        var slot = Slot();
        var reservation = Reservation.Create(slot, "u1", "用户1", Now);
        Assert.Equal(ReservationStatus.PendingReview, reservation.Status);
        Assert.Single(reservation.Participants);
        Assert.True(reservation.Participants[0].IsInitiator);
        Assert.Equal("u1", reservation.RequesterId);
    }

    [Fact]
    public void Reservation_AddParticipant_Rejects_Duplicate_And_Capacity()
    {
        var slot = Slot(capacity: 2);
        var reservation = ReservationFor(slot);
        reservation.AddParticipant("u2", "用户2", slot.Capacity, Now);
        slot.Reserve(1);

        Assert.Throws<DomainException>(() =>
            reservation.AddParticipant("u2", "用户2", slot.Capacity, Now));
        Assert.Throws<DomainException>(() =>
            reservation.AddParticipant("u3", "用户3", slot.Capacity, Now));
    }

    [Fact]
    public void Reservation_RemoveParticipant_Only_Initiator_And_Not_Self()
    {
        var slot = Slot(capacity: 3);
        var reservation = ReservationFor(slot);
        reservation.AddParticipant("u2", "用户2", slot.Capacity, Now);

        Assert.Throws<DomainException>(() =>
            reservation.RemoveParticipant("u2", "u2", Now));
        Assert.Throws<DomainException>(() =>
            reservation.RemoveParticipant("u1", "u1", Now));

        var removed = reservation.RemoveParticipant("u2", "u1", Now);
        Assert.Equal("u2", removed.UserId);
        Assert.Single(reservation.Participants);
    }

    [Fact]
    public void Reservation_Status_Transitions_Are_Guarded()
    {
        var slot = Slot();
        var reservation = ReservationFor(slot);
        reservation.Approve(Now);
        Assert.Equal(ReservationStatus.Approved, reservation.Status);
        Assert.Throws<DomainException>(() => reservation.Approve(Now));
        Assert.Throws<DomainException>(() => reservation.Reject(Now));
        Assert.Throws<DomainException>(() => reservation.Complete(slot.EndTime.AddTicks(-1)));
        reservation.Complete(slot.EndTime);
        Assert.Equal(ReservationStatus.Completed, reservation.Status);
        Assert.Throws<DomainException>(() => reservation.Cancel(null, Now));
    }

    [Fact]
    public void BookingRestriction_Third_Violation_Bans_Seven_Days_And_Resets()
    {
        var restriction = new BookingRestriction("u1");
        var t0 = Now;
        restriction.RecordViolation(t0);
        Assert.False(restriction.IsBanned(t0));
        restriction.RecordViolation(t0.AddDays(1));
        Assert.False(restriction.IsBanned(t0.AddDays(1)));

        var third = t0.AddDays(2);
        restriction.RecordViolation(third);
        Assert.True(restriction.IsBanned(third));
        Assert.Equal(3, restriction.ViolationCount);
        Assert.Equal(third.AddDays(7), restriction.BannedUntil);

        Assert.True(restriction.IsBanned(third.AddDays(7).AddSeconds(-1)));
        Assert.False(restriction.IsBanned(third.AddDays(7)));

        restriction.ResetIfExpired(third.AddDays(7));
        Assert.Equal(0, restriction.ViolationCount);
        Assert.Null(restriction.BannedUntil);
    }

    [Fact]
    public void SwapRequest_Requires_Approved_Reservations_And_Different_Venues()
    {
        var sourceSlot = Slot(venueId: 1);
        var targetSlot = Slot(venueId: 2);
        var source = ReservationFor(sourceSlot, "u1");
        var target = ReservationFor(targetSlot, "u2");

        Assert.Throws<DomainException>(() => SwapRequest.Create(source, target, "u1", Now));

        source.Approve(Now);
        target.Approve(Now);
        var request = SwapRequest.Create(source, target, "u1", Now);
        Assert.Equal(SwapRequestStatus.PendingTarget, request.Status);
        Assert.NotNull(request.RequesterConfirmedAt);

        Assert.Throws<DomainException>(() => request.ConfirmByTarget("u1", Now));
        request.ConfirmByTarget("u2", Now.AddMinutes(1));
        Assert.Equal(SwapRequestStatus.Effective, request.Status);
        Assert.NotNull(request.TargetConfirmedAt);
    }

    [Fact]
    public void SwapRequest_Reject_And_Withdraw_Guards()
    {
        var sourceSlot = Slot(venueId: 1);
        var targetSlot = Slot(venueId: 2);
        var source = ReservationFor(sourceSlot, "u1");
        var target = ReservationFor(targetSlot, "u2");
        source.Approve(Now);
        target.Approve(Now);

        var request = SwapRequest.Create(source, target, "u1", Now);
        Assert.Throws<DomainException>(() => request.RejectByTarget("u1", null, Now));
        request.RejectByTarget("u2", "时间不合适", Now);
        Assert.Equal(SwapRequestStatus.Rejected, request.Status);

        var request2 = SwapRequest.Create(source, target, "u1", Now);
        Assert.Throws<DomainException>(() => request2.WithdrawByRequester("u2", null, Now));
        request2.WithdrawByRequester("u1", null, Now);
        Assert.Equal(SwapRequestStatus.Withdrawn, request2.Status);
    }

    [Fact]
    public void Venue_Can_Be_Deactivated_And_Reactivated()
    {
        var venue = new Venue("1号场", "篮球", "体育馆", Now);
        Assert.True(venue.IsActive);
        venue.Deactivate();
        Assert.False(venue.IsActive);
        venue.Activate();
        Assert.True(venue.IsActive);
        Assert.Throws<DomainException>(() => venue.Update(" ", "篮球", "体育馆"));
    }
}
