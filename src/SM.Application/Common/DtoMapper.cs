using SM.Application.DTOs;
using SM.Domain.Entities;

namespace SM.Application.Common;

public static class DtoMapper
{
    public static VenueDto ToDto(Venue venue) => new(
        venue.Id,
        venue.Name,
        venue.Type,
        venue.Location,
        venue.IsActive,
        venue.CreatedAt);

    public static VenueSlotDto ToDto(VenueSlot slot, DateTime now) => new(
        slot.Id,
        slot.VenueId,
        slot.Venue?.Name ?? string.Empty,
        slot.StartTime,
        slot.EndTime,
        slot.Capacity,
        slot.OccupiedCount,
        slot.Remaining,
        slot.IsFull,
        slot.IsStarted(now));

    public static ReservationDto ToDto(Reservation reservation)
    {
        var participants = reservation.Participants
            .Select(p => new ParticipantDto(p.UserId, p.DisplayName, p.JoinedAt, p.IsInitiator))
            .ToList();
        var requesterName = participants.FirstOrDefault(p => p.IsInitiator)?.DisplayName
                            ?? reservation.RequesterId;
        var slot = reservation.VenueSlot;
        var venue = slot?.Venue;

        return new ReservationDto(
            reservation.Id,
            reservation.VenueSlotId,
            venue?.Name ?? string.Empty,
            venue?.Type ?? string.Empty,
            venue?.Location ?? string.Empty,
            slot?.StartTime ?? default,
            slot?.EndTime ?? default,
            reservation.Status,
            reservation.RequesterId,
            requesterName,
            participants,
            reservation.CreatedAt,
            reservation.UpdatedAt,
            reservation.CancelReason);
    }

    public static SwapRequestDto ToDto(SwapRequest request)
    {
        var source = request.SourceReservation;
        var target = request.TargetReservation;

        return new SwapRequestDto(
            request.Id,
            request.SourceReservationId,
            request.TargetReservationId,
            request.RequesterId,
            target?.RequesterId ?? string.Empty,
            source?.Participants.FirstOrDefault(p => p.IsInitiator)?.DisplayName ?? source?.RequesterId ?? string.Empty,
            target?.Participants.FirstOrDefault(p => p.IsInitiator)?.DisplayName ?? target?.RequesterId ?? string.Empty,
            source?.VenueSlot?.Venue?.Name ?? string.Empty,
            source?.VenueSlot?.StartTime ?? default,
            target?.VenueSlot?.Venue?.Name ?? string.Empty,
            target?.VenueSlot?.StartTime ?? default,
            request.Status,
            request.RequesterConfirmedAt,
            request.TargetConfirmedAt,
            request.CreatedAt,
            request.UpdatedAt,
            request.Reason);
    }
}
