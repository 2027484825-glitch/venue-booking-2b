namespace SM.Domain.Entities;

public class AuditLog
{
    public int Id { get; private set; }
    public string ActorId { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public int EntityId { get; private set; }
    public string? Reason { get; private set; }
    public string? Result { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AuditLog()
    {
    }

    public AuditLog(
        string actorId,
        string action,
        string entityType,
        int entityId,
        string? reason,
        string? result,
        DateTime createdAt)
    {
        ActorId = actorId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Reason = reason;
        Result = result;
        CreatedAt = createdAt;
    }
}
