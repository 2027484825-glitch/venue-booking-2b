using SM.Domain.Enums;

namespace SM.Application.DTOs;

public sealed record ParticipantDto(
    string UserId,
    string DisplayName,
    DateTime JoinedAt,
    bool IsInitiator);

public sealed record ReservationDto(
    int Id,
    int VenueSlotId,
    string VenueName,
    string VenueType,
    string VenueLocation,
    DateTime StartTime,
    DateTime EndTime,
    ReservationStatus Status,
    string RequesterId,
    string RequesterDisplayName,
    IReadOnlyList<ParticipantDto> Participants,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? CancelReason)
{
    public int ParticipantCount => Participants.Count;
    public bool IsActive => Status is ReservationStatus.PendingReview or ReservationStatus.Approved;
}

public sealed record BookingRestrictionDto(
    string UserId,
    int ViolationCount,
    DateTime? BannedUntil,
    bool IsBanned);
