using SM.Domain.Entities;

namespace SM.Domain.Repositories;

public interface IBookingRestrictionRepository
{
    Task<BookingRestriction?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    Task AddAsync(BookingRestriction restriction, CancellationToken cancellationToken = default);
}
