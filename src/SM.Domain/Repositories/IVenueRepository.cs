using SM.Domain.Entities;

namespace SM.Domain.Repositories;

public interface IVenueRepository
{
    Task<Venue?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<List<Venue>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default);

    Task AddAsync(Venue venue, CancellationToken cancellationToken = default);
}
