using SM.Domain.Entities;

namespace SM.Domain.Repositories;

public interface IAuditLogRepository
{
    Task<List<AuditLog>> ListRecentAsync(int take, CancellationToken cancellationToken = default);

    Task AddAsync(AuditLog log, CancellationToken cancellationToken = default);
}
