using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Domain.Repositories;

namespace SM.Infrastructure.Persistence.Repositories;

public sealed class ReservationRepository : IReservationRepository
{
    private readonly ApplicationDbContext _db;

    public ReservationRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<Reservation?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _db.Reservations
            .Include(r => r.VenueSlot)
            .ThenInclude(s => s.Venue)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<List<Reservation>> ListByUserAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await _db.Reservations
            .AsNoTracking()
            .Include(r => r.VenueSlot)
            .ThenInclude(s => s.Venue)
            .Where(r => r.RequesterId == userId || r.Participants.Any(p => p.UserId == userId))
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

    public async Task<List<Reservation>> ListAllAsync(
        ReservationStatus? status = null,
        int? venueId = null,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Reservations
            .AsNoTracking()
            .Include(r => r.VenueSlot)
            .ThenInclude(s => s.Venue)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (venueId.HasValue)
        {
            query = query.Where(r => r.VenueSlot.VenueId == venueId.Value);
        }

        if (!string.IsNullOrWhiteSpace(userId))
        {
            var id = userId.Trim();
            query = query.Where(r => r.RequesterId == id || r.Participants.Any(p => p.UserId == id));
        }

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Reservation>> ListActiveBySlotAsync(
        int venueSlotId,
        CancellationToken cancellationToken = default) =>
        await _db.Reservations
            .Where(r => r.VenueSlotId == venueSlotId &&
                        (r.Status == ReservationStatus.PendingReview || r.Status == ReservationStatus.Approved))
            .ToListAsync(cancellationToken);

    public Task<bool> HasActiveSeatAsync(
        int venueSlotId,
        string userId,
        int? excludeReservationId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Reservations.Where(r =>
            r.VenueSlotId == venueSlotId &&
            (r.Status == ReservationStatus.PendingReview || r.Status == ReservationStatus.Approved) &&
            r.Participants.Any(p => p.UserId == userId));

        if (excludeReservationId.HasValue)
        {
            query = query.Where(r => r.Id != excludeReservationId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task<int> CountByStatusAsync(
        ReservationStatus status,
        CancellationToken cancellationToken = default) =>
        _db.Reservations.CountAsync(r => r.Status == status, cancellationToken);

    public async Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        await _db.Reservations.AddAsync(reservation, cancellationToken);
    }
}
