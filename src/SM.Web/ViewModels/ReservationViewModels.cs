using SM.Application.DTOs;
using SM.Domain.Enums;

namespace SM.Web.ViewModels;

public sealed class ReservationCreateViewModel
{
    public int VenueSlotId { get; set; }
    public VenueSlotDto? Slot { get; set; }
    public List<string?> People { get; set; } = [];
    public string? ParticipantsInput { get; set; } // 兼容旧页面的批量输入
}

public sealed class ReservationDetailsViewModel
{
    public ReservationDto Reservation { get; init; } = null!;
    public string CurrentUserId { get; init; } = string.Empty;
    public string? NewParticipantInput { get; set; }
}

public sealed class ReservationMyViewModel
{
    public IReadOnlyList<ReservationDto> Reservations { get; init; } = Array.Empty<ReservationDto>();
    public string CurrentUserId { get; init; } = string.Empty;
    public BookingRestrictionDto? Restriction { get; init; }
}

public sealed class AdminReservationListViewModel
{
    public IReadOnlyList<ReservationDto> Reservations { get; init; } = Array.Empty<ReservationDto>();
    public IReadOnlyList<VenueDto> Venues { get; init; } = Array.Empty<VenueDto>();
    public ReservationStatus? Status { get; init; }
    public int? VenueId { get; init; }
    public string? UserId { get; init; }
}

public sealed class AdminReservationDetailsViewModel
{
    public ReservationDto Reservation { get; init; } = null!;
    public string? ForceCancelReason { get; set; }
    public string? RejectReason { get; set; }
}

public sealed class AdminDashboardViewModel
{
    public AdminDashboardDto Dashboard { get; init; } = null!;
}
