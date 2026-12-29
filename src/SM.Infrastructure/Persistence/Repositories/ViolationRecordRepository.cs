using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Repositories;

namespace SM.Infrastructure.Persistence.Repositories;

public sealed class ViolationRecordRepository : IViolationRecordRepository
{
    private readonly ApplicationDbContext _db;

    public ViolationRecordRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ViolationRecord>> ListByUserAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await _db.ViolationRecords
            .Where(v => v.UserId == userId)
            .OrderByDescending(v => v.OccurredAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(ViolationRecord record, CancellationToken cancellationToken = default)
    {
        await _db.ViolationRecords.AddAsync(record, cancellationToken);
    }
}
