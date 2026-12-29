using SM.Domain.Entities;

namespace SM.Domain.Repositories;

public interface IViolationRecordRepository
{
    Task<List<ViolationRecord>> ListByUserAsync(string userId, CancellationToken cancellationToken = default);

    Task AddAsync(ViolationRecord record, CancellationToken cancellationToken = default);
}
