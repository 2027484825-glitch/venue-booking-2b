using SM.Domain.Entities;
using SM.Domain.Enums;

namespace SM.Domain.Repositories;

public interface IReservationRepository
{
    Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<List<Reservation>> ListByUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<List<Reservation>> ListAllAsync(
        ReservationStatus? status = null,
        int? venueId = null,
        string? userId = null,
        CancellationToken cancellationToken = default);

    Task<List<Reservation>> ListActiveBySlotAsync(int venueSlotId, CancellationToken cancellationToken = default);

    Task<bool> HasActiveSeatAsync(
        int venueSlotId,
        string userId,
        int? excludeReservationId = null,
        CancellationToken cancellationToken = default);

    Task<int> CountByStatusAsync(ReservationStatus status, CancellationToken cancellationToken = default);

    Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default);
}
