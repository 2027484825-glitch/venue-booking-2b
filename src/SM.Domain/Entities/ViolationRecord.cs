namespace SM.Domain.Entities;

public class ViolationRecord
{
    public int Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public int? ReservationId { get; private set; }
    public DateTime OccurredAt { get; private set; }
    public string Reason { get; private set; } = string.Empty;

    private ViolationRecord()
    {
    }

    public ViolationRecord(string userId, int? reservationId, DateTime occurredAt, string reason)
    {
        UserId = userId;
        ReservationId = reservationId;
        OccurredAt = occurredAt;
        Reason = reason;
    }
}
