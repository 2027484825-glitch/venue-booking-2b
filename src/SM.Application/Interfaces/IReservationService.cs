using SM.Application.Common;
using SM.Application.DTOs;
using SM.Domain.Enums;

namespace SM.Application.Interfaces;

public interface IReservationService
{
    Task<ServiceResult<IReadOnlyList<VenueSlotDto>>> GetSlotsAsync(
        int venueId,
        DateTime date,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<VenueSlotDto>> GetSlotAsync(
        int venueSlotId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> CreateAsync(
        int venueSlotId,
        string currentUserId,
        string currentDisplayName,
        IReadOnlyCollection<string> participantInputs,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<ReservationDto>>> ListMineAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> GetAsync(
        int id,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> CancelAsync(
        int id,
        string currentUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> AddParticipantAsync(
        int id,
        string actorId,
        string userInput,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> RemoveParticipantAsync(
        int id,
        string actorId,
        string participantUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<ReservationDto>>> AdminListAsync(
        ReservationStatus? status,
        int? venueId,
        string? userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> ApproveAsync(
        int id,
        string adminId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> RejectAsync(
        int id,
        string adminId,
        string? reason,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> ForceCancelAsync(
        int id,
        string adminId,
        string reason,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReservationDto>> CompleteAsync(
        int id,
        string adminId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<BookingRestrictionDto>> GetRestrictionAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminDashboardDto>> GetDashboardAsync(
        CancellationToken cancellationToken = default);
}
