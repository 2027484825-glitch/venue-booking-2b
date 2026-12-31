using SM.Domain.Common;
using SM.Domain.Enums;
using SM.Domain.ValueObjects;

namespace SM.Domain.Entities;

public class Reservation
{
    public int Id { get; private set; }
    public int VenueSlotId { get; private set; }
    public string RequesterId { get; private set; } = string.Empty;
    public ReservationStatus Status { get; private set; }
    private readonly List<Participant> _participants = new();
    public IReadOnlyList<Participant> Participants => _participants.AsReadOnly();
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? CancelReason { get; private set; }
    public VenueSlot VenueSlot { get; private set; } = null!;

    private Reservation()
    {
    }

    public static Reservation Create(
        VenueSlot slot,
        string requesterId,
        string requesterDisplayName,
        DateTime now)
    {
        ArgumentNullException.ThrowIfNull(slot);

        if (string.IsNullOrWhiteSpace(requesterId))
        {
            throw new DomainException("预约发起人不能为空。");
        }

        slot.EnsureBookable(now);

        var reservation = new Reservation
        {
            VenueSlot = slot,
            VenueSlotId = slot.Id,
            RequesterId = requesterId,
            Status = ReservationStatus.PendingReview,
            CreatedAt = now,
            UpdatedAt = now
        };
        reservation._participants.Add(new Participant(requesterId, requesterDisplayName, now, true));
        return reservation;
    }

    public bool IsActive => Status is ReservationStatus.PendingReview or ReservationStatus.Approved;

    public bool IsRequester(string userId) => string.Equals(RequesterId, userId, StringComparison.Ordinal);

    public bool IsParticipant(string userId) =>
        Participants.Any(p => string.Equals(p.UserId, userId, StringComparison.Ordinal));

    public void AddParticipant(string userId, string displayName, int capacity, DateTime now)
    {
        EnsureRosterEditable(now);
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new DomainException("参与者用户编号不能为空。");
        }

        if (IsParticipant(userId))
        {
            throw new DomainException("该用户已在名单中。");
        }

        if (Participants.Count >= capacity)
        {
            throw new DomainException("该时段已满，无法添加参与者。");
        }

        _participants.Add(new Participant(userId, displayName, now, false));
        UpdatedAt = now;
    }

    public Participant RemoveParticipant(string userId, string actorId, DateTime now)
    {
        EnsureRosterEditable(now);
        if (!IsRequester(actorId))
        {
            throw new DomainException("仅预约发起人可以移除参与者。");
        }

        if (string.Equals(userId, RequesterId, StringComparison.Ordinal))
        {
            throw new DomainException("发起人不能移除自己。");
        }

        var participant = Participants.FirstOrDefault(p =>
            string.Equals(p.UserId, userId, StringComparison.Ordinal));
        if (participant is null)
        {
            throw new DomainException("该用户不在名单中。");
        }

        _participants.Remove(participant);
        UpdatedAt = now;
        return participant;
    }

    public void Approve(DateTime now)
    {
        if (Status != ReservationStatus.PendingReview)
        {
            throw new DomainException("只有待审核的预约可以通过。");
        }

        Status = ReservationStatus.Approved;
        UpdatedAt = now;
    }

    public void Reject(DateTime now)
    {
        if (Status != ReservationStatus.PendingReview)
        {
            throw new DomainException("只有待审核的预约可以拒绝。");
        }

        Status = ReservationStatus.Rejected;
        UpdatedAt = now;
    }

    public void Cancel(string? reason, DateTime now)
    {
        if (!IsActive)
        {
            throw new DomainException("该预约当前状态不能取消。");
        }

        Status = ReservationStatus.Cancelled;
        CancelledAt = now;
        CancelReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = now;
    }

    public void ForceCancel(string reason, DateTime now)
    {
        if (!IsActive)
        {
            throw new DomainException("该预约当前状态不能强制取消。");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("强制取消必须填写原因。");
        }

        Status = ReservationStatus.Cancelled;
        CancelledAt = now;
        CancelReason = reason.Trim();
        UpdatedAt = now;
    }

    public void Complete(DateTime now)
    {
        if (Status != ReservationStatus.Approved)
        {
            throw new DomainException("只有已通过的预约可以完成。");
        }

        if (!VenueSlot.IsEnded(now))
        {
            throw new DomainException("时段尚未结束，无法标记完成。");
        }

        Status = ReservationStatus.Completed;
        UpdatedAt = now;
    }

    public void ChangeSlot(VenueSlot newSlot, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(newSlot);
        if (Status != ReservationStatus.Approved)
        {
            throw new DomainException("只有已通过的预约可以调换时段。");
        }

        VenueSlot = newSlot;
        VenueSlotId = newSlot.Id;
        UpdatedAt = now;
    }

    private void EnsureRosterEditable(DateTime now)
    {
        if (!IsActive)
        {
            throw new DomainException("该预约当前状态不能修改名单。");
        }

        if (VenueSlot.IsStarted(now))
        {
            throw new DomainException("该时段已开场，无法修改名单。");
        }
    }
}
