namespace SM.Domain.ValueObjects;

/// <summary>拼场参与者值对象；仅存于 Reservation.Participants 的 JSON 列，不建独立表。</summary>
public sealed class Participant
{
    public string UserId { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public DateTime JoinedAt { get; private set; }
    public bool IsInitiator { get; private set; }

    // EF Core / JSON 反序列化需要
    private Participant()
    {
    }

    public Participant(string userId, string displayName, DateTime joinedAt, bool isInitiator)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("参与者用户编号不能为空。", nameof(userId));
        }

        UserId = userId;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? "未命名用户" : displayName;
        JoinedAt = joinedAt;
        IsInitiator = isInitiator;
    }
}
