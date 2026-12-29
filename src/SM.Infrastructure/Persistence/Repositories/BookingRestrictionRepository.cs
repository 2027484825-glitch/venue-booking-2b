using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Repositories;

namespace SM.Infrastructure.Persistence.Repositories;

public sealed class BookingRestrictionRepository : IBookingRestrictionRepository
{
    private readonly ApplicationDbContext _db;

    public BookingRestrictionRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<BookingRestriction?> GetByUserIdAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        _db.BookingRestrictions.FirstOrDefaultAsync(b => b.UserId == userId, cancellationToken);

    public async Task AddAsync(BookingRestriction restriction, CancellationToken cancellationToken = default)
    {
        await _db.BookingRestrictions.AddAsync(restriction, cancellationToken);
    }
}
