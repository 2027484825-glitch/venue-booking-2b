namespace SM.Application.DTOs;

public sealed record VenueDto(
    int Id,
    string Name,
    string Type,
    string Location,
    bool IsActive,
    DateTime CreatedAt);

public sealed record VenueSlotDto(
    int Id,
    int VenueId,
    string VenueName,
    DateTime StartTime,
    DateTime EndTime,
    int Capacity,
    int OccupiedCount,
    int Remaining,
    bool IsFull,
    bool IsStarted);
