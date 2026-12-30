namespace SM.Application.DTOs;

public sealed record AdminDashboardDto(
    int PendingCount,
    int ApprovedCount,
    int ActiveVenueCount);
