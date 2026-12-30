using SM.Domain.Common;
using SM.Domain.Entities;
using SM.Domain.ValueObjects;
using Xunit;

namespace SM.Domain.Tests;

public class SlotBoundaryTests
{
    private static readonly DateTime Start = new(2030, 1, 1, 23, 0, 0);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(int.MaxValue)]
    public void InvalidQuantity_PreservesOccupiedCount(int quantity)
    {
        var slot = new VenueSlot(1, Start, Start.AddHours(1), 3);
        slot.Reserve(2);
        Assert.Throws<DomainException>(() => slot.Reserve(quantity));
        Assert.Equal(2, slot.OccupiedCount);
        slot.EnsureCapacity(1);
        Assert.Equal(1, slot.Remaining);
        slot.Reserve(1);
        Assert.True(slot.IsFull);
        Assert.Throws<DomainException>(() => slot.Release(4));
        Assert.Equal(3, slot.OccupiedCount);
    }

    [Fact]
    public void Midnight_IsInTheNextSlotOnly()
    {
        var midnight = Start.AddHours(1);
        var first = new TimeRange(Start, midnight);
        var second = new TimeRange(midnight, midnight.AddHours(1));
        Assert.False(first.Contains(midnight));
        Assert.True(second.Contains(midnight));
        Assert.False(first.Overlaps(second));
        Assert.True(first.Overlaps(new TimeRange(midnight.AddTicks(-1), second.End)));
    }

    [Fact]
    public void ThirdViolation_StartsExactlySevenDays_ThenNewCycle()
    {
        var restriction = new BookingRestriction("a");
        restriction.RecordViolation(Start.AddDays(-2));
        restriction.RecordViolation(Start.AddDays(-1));
        Assert.True(restriction.CanBook(Start));
        restriction.RecordViolation(Start);
        var end = Start.AddDays(7);
        Assert.Equal(end, restriction.BannedUntil);
        Assert.False(restriction.CanBook(end.AddTicks(-1)));
        Assert.True(restriction.CanBook(end));
        Assert.Equal(0, restriction.ViolationCount);
        restriction.RecordViolation(end);
        Assert.Equal(1, restriction.ViolationCount);
        Assert.Null(restriction.BannedUntil);
    }
}
