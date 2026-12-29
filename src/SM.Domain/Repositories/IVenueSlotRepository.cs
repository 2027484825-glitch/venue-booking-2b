using SM.Domain.Entities;

namespace SM.Domain.Repositories;

public interface IVenueSlotRepository
{
    Task<VenueSlot?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<List<VenueSlot>> ListByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);

    Task<List<VenueSlot>> ListByVenueAndDateAsync(
        int venueId,
        DateTime date,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        int venueId,
        DateTime startTime,
        CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<VenueSlot> slots, CancellationToken cancellationToken = default);
}
