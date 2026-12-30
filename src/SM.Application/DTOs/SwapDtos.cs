using SM.Domain.Enums;

namespace SM.Application.DTOs;

public sealed record SwapRequestDto(
    int Id,
    int SourceReservationId,
    int TargetReservationId,
    string RequesterId,
    string TargetRequesterId,
    string SourceRequesterName,
    string TargetRequesterName,
    string SourceVenueName,
    DateTime SourceStartTime,
    string TargetVenueName,
    DateTime TargetStartTime,
    SwapRequestStatus Status,
    DateTime? RequesterConfirmedAt,
    DateTime? TargetConfirmedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? Reason);
