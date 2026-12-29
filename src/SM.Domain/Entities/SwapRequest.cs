using SM.Domain.Common;
using SM.Domain.Enums;

namespace SM.Domain.Entities;

public class SwapRequest
{
    public int Id { get; private set; }
    public int SourceReservationId { get; private set; }
    public int TargetReservationId { get; private set; }
    public string RequesterId { get; private set; } = string.Empty;
    public SwapRequestStatus Status { get; private set; }
    public DateTime? RequesterConfirmedAt { get; private set; }
    public DateTime? TargetConfirmedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public string? Reason { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();
    public Reservation SourceReservation { get; private set; } = null!;
    public Reservation TargetReservation { get; private set; } = null!;

    private SwapRequest()
    {
    }

    public static SwapRequest Create(Reservation source, Reservation target, string requesterId, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (ReferenceEquals(source, target) || (source.Id != 0 && source.Id == target.Id))
        {
            throw new DomainException("不能与自己的预约调换。");
        }

        if (!source.IsRequester(requesterId))
        {
            throw new DomainException("只有预约发起人可以发起调换。");
        }

        if (string.Equals(source.RequesterId, target.RequesterId, StringComparison.Ordinal))
        {
            throw new DomainException("两条预约必须属于不同发起人。");
        }

        if (source.Status != ReservationStatus.Approved || target.Status != ReservationStatus.Approved)
        {
            throw new DomainException("只有已通过的预约才能调换。");
        }

        if (source.VenueSlot.VenueId == target.VenueSlot.VenueId)
        {
            throw new DomainException("本期仅支持跨场地调换。");
        }

        return new SwapRequest
        {
            SourceReservation = source,
            TargetReservation = target,
            SourceReservationId = source.Id,
            TargetReservationId = target.Id,
            RequesterId = requesterId,
            Status = SwapRequestStatus.PendingTarget,
            RequesterConfirmedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public bool IsPending => Status == SwapRequestStatus.PendingTarget;

    public void ConfirmByTarget(string actorId, DateTime now)
    {
        if (Status != SwapRequestStatus.PendingTarget)
        {
            throw new DomainException("该调换申请当前状态不能确认。");
        }

        if (!TargetReservation.IsRequester(actorId))
        {
            throw new DomainException("只有目标预约发起人可以确认调换。");
        }

        TargetConfirmedAt = now;
        Status = SwapRequestStatus.Effective;
        UpdatedAt = now;
    }

    public void RejectByTarget(string actorId, string? reason, DateTime now)
    {
        if (Status != SwapRequestStatus.PendingTarget)
        {
            throw new DomainException("该调换申请当前状态不能拒绝。");
        }

        if (!TargetReservation.IsRequester(actorId))
        {
            throw new DomainException("只有目标预约发起人可以拒绝调换。");
        }

        Status = SwapRequestStatus.Rejected;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = now;
    }

    public void WithdrawByRequester(string actorId, string? reason, DateTime now)
    {
        if (Status != SwapRequestStatus.PendingTarget)
        {
            throw new DomainException("该调换申请当前状态不能撤回。");
        }

        if (!string.Equals(RequesterId, actorId, StringComparison.Ordinal))
        {
            throw new DomainException("只有发起人可以撤回调换申请。");
        }

        Status = SwapRequestStatus.Withdrawn;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = now;
    }

    public void Cancel(string? reason, DateTime now)
    {
        if (Status != SwapRequestStatus.PendingTarget)
        {
            return;
        }

        Status = SwapRequestStatus.Cancelled;
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        UpdatedAt = now;
    }
}
