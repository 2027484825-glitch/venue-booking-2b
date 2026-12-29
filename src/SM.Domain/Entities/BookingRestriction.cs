using SM.Domain.Common;

namespace SM.Domain.Entities;

/// <summary>按用户维护的预约资格：本期违约次数与禁约截止时间。</summary>
public class BookingRestriction
{
    public string UserId { get; private set; } = string.Empty;
    public int ViolationCount { get; private set; }
    public DateTime? BannedUntil { get; private set; }
    public DateTime? LastViolationAt { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private BookingRestriction()
    {
    }

    public BookingRestriction(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("用户编号不能为空。");
        }

        UserId = userId;
    }

    public bool IsBanned(DateTime now) => BannedUntil.HasValue && now < BannedUntil.Value;

    public bool CanBook(DateTime now)
    {
        ResetIfExpired(now);
        return !IsBanned(now);
    }

    public void RecordViolation(DateTime now)
    {
        ResetIfExpired(now);

        ViolationCount++;
        LastViolationAt = now;

        if (ViolationCount >= 3 && !IsBanned(now) && !BannedUntil.HasValue)
        {
            BannedUntil = now.AddDays(7);
        }
    }

    public void ResetIfExpired(DateTime now)
    {
        if (BannedUntil.HasValue && now >= BannedUntil.Value)
        {
            ViolationCount = 0;
            BannedUntil = null;
        }
    }
}
