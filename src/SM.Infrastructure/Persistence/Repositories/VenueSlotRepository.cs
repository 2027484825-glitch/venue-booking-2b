using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Repositories;

namespace SM.Infrastructure.Persistence.Repositories;

public sealed class VenueSlotRepository : IVenueSlotRepository
{
    private readonly ApplicationDbContext _db;

    public VenueSlotRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<VenueSlot?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _db.VenueSlots
            .Include(s => s.Venue)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<List<VenueSlot>> ListByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return new List<VenueSlot>();
        }

        return await _db.VenueSlots
            .Include(s => s.Venue)
            .Where(s => idList.Contains(s.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<VenueSlot>> ListByVenueAndDateAsync(
        int venueId,
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        return await _db.VenueSlots
            .Include(s => s.Venue)
            .Where(s => s.VenueId == venueId && s.StartTime >= start && s.StartTime < end)
            .OrderBy(s => s.StartTime)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(
        int venueId,
        DateTime startTime,
        CancellationToken cancellationToken = default) =>
        _db.VenueSlots.AnyAsync(s => s.VenueId == venueId && s.StartTime == startTime, cancellationToken);

    public async Task AddRangeAsync(
        IEnumerable<VenueSlot> slots,
        CancellationToken cancellationToken = default)
    {
        await _db.VenueSlots.AddRangeAsync(slots, cancellationToken);
    }
}
