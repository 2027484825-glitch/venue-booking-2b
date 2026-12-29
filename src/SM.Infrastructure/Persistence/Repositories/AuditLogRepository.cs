using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;
using SM.Domain.Repositories;

namespace SM.Infrastructure.Persistence.Repositories;

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _db;

    public AuditLogRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<AuditLog>> ListRecentAsync(
        int take,
        CancellationToken cancellationToken = default) =>
        await _db.AuditLogs
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(AuditLog log, CancellationToken cancellationToken = default)
    {
        await _db.AuditLogs.AddAsync(log, cancellationToken);
    }
}
