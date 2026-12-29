using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Repositories;

namespace SM.Infrastructure.Persistence.Repositories;

public sealed class VenueRepository : IVenueRepository
{
    private readonly ApplicationDbContext _db;

    public VenueRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<Venue?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _db.Venues.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task<List<Venue>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = _db.Venues.AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(v => v.IsActive);
        }

        return await query.OrderBy(v => v.Id).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Venue venue, CancellationToken cancellationToken = default)
    {
        await _db.Venues.AddAsync(venue, cancellationToken);
    }
}
