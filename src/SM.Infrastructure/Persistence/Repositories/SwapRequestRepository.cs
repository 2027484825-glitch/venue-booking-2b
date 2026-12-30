using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Domain.Repositories;

namespace SM.Infrastructure.Persistence.Repositories;

public sealed class SwapRequestRepository : ISwapRequestRepository
{
    private readonly ApplicationDbContext _db;

    public SwapRequestRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<SwapRequest?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        QueryWithReservations().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<List<SwapRequest>> ListByUserAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await QueryWithReservations()
            .Where(s => s.RequesterId == userId || s.TargetReservation.RequesterId == userId)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<List<SwapRequest>> ListPendingByReservationAsync(
        int reservationId,
        CancellationToken cancellationToken = default) =>
        await _db.SwapRequests
            .Where(s => s.Status == SwapRequestStatus.PendingTarget &&
                        (s.SourceReservationId == reservationId || s.TargetReservationId == reservationId))
            .ToListAsync(cancellationToken);

    public Task<bool> HasPendingAsync(
        int sourceReservationId,
        int targetReservationId,
        CancellationToken cancellationToken = default) =>
        _db.SwapRequests.AnyAsync(
            s => s.Status == SwapRequestStatus.PendingTarget &&
                 ((s.SourceReservationId == sourceReservationId && s.TargetReservationId == targetReservationId) ||
                  (s.SourceReservationId == targetReservationId && s.TargetReservationId == sourceReservationId)),
            cancellationToken);

    public async Task AddAsync(SwapRequest request, CancellationToken cancellationToken = default)
    {
        await _db.SwapRequests.AddAsync(request, cancellationToken);
    }

    private IQueryable<SwapRequest> QueryWithReservations() =>
        _db.SwapRequests
            .Include(s => s.SourceReservation)
            .ThenInclude(r => r.VenueSlot)
            .ThenInclude(slot => slot.Venue)
            .Include(s => s.TargetReservation)
            .ThenInclude(r => r.VenueSlot)
            .ThenInclude(slot => slot.Venue);
}
