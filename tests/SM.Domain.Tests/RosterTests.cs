using SM.Domain.Common;
using SM.Domain.Entities;
using SM.Domain.ValueObjects;
using Xunit;

namespace SM.Domain.Tests;

public class RosterTests
{
    private static readonly DateTime Start = new(2030, 1, 1, 18, 0, 0);

    [Fact]
    public void Roster_CannotBeClearedOrBypassInitiatorChecks()
    {
        var slot = new VenueSlot(1, Start, Start.AddHours(1), 3);
        var order = Reservation.Create(slot, "a", "甲", Start.AddHours(-2));
        var roster = Assert.IsAssignableFrom<ICollection<Participant>>(order.Participants);
        Assert.True(roster.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => roster.Clear());
        Assert.Throws<NotSupportedException>(() => roster.Add(new Participant("b", "乙", Start, true)));
        Assert.True(Assert.Single(order.Participants).IsInitiator);
    }

    [Fact]
    public void Roster_LastTickBeforeStartAllowed_ThenFrozen()
    {
        var slot = new VenueSlot(1, Start, Start.AddHours(1), 3);
        var order = Reservation.Create(slot, "a", "甲", Start.AddHours(-2));
        order.Approve(Start.AddHours(-1));
        order.AddParticipant("b", "乙", 3, Start.AddTicks(-1));
        Assert.Throws<DomainException>(() => order.AddParticipant("b", "改名", 3, Start.AddTicks(-1)));
        Assert.Throws<DomainException>(() => order.RemoveParticipant("b", "a", Start));
        Assert.Throws<DomainException>(() => order.AddParticipant("c", "丙", 3, Start));
        Assert.Equal(2, order.Participants.Count);
    }
}
