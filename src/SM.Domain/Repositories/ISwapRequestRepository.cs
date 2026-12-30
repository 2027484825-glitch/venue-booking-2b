using SM.Domain.Entities;

namespace SM.Domain.Repositories;

public interface ISwapRequestRepository
{
    Task<SwapRequest?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<List<SwapRequest>> ListByUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<List<SwapRequest>> ListPendingByReservationAsync(
        int reservationId,
        CancellationToken cancellationToken = default);

    Task<bool> HasPendingAsync(
        int sourceReservationId,
        int targetReservationId,
        CancellationToken cancellationToken = default);

    Task AddAsync(SwapRequest request, CancellationToken cancellationToken = default);
}
