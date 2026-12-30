using SM.Application.Common;
using SM.Application.DTOs;
using SM.Application.Interfaces;
using SM.Domain.Abstractions;
using SM.Domain.Common;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Domain.Repositories;

namespace SM.Application.Services;

public sealed class SwapService : ISwapService
{
    private readonly ISwapRequestRepository _swaps;
    private readonly IReservationRepository _reservations;
    private readonly IAuditLogRepository _auditLogs;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public SwapService(
        ISwapRequestRepository swaps,
        IReservationRepository reservations,
        IAuditLogRepository auditLogs,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _swaps = swaps;
        _reservations = reservations;
        _auditLogs = auditLogs;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<ServiceResult<SwapRequestDto>> CreateAsync(
        int sourceReservationId,
        int targetReservationId,
        string requesterId,
        CancellationToken cancellationToken = default)
    {
        var source = await _reservations.GetByIdAsync(sourceReservationId, cancellationToken);
        var target = await _reservations.GetByIdAsync(targetReservationId, cancellationToken);
        if (source is null || target is null)
        {
            return ServiceResult<SwapRequestDto>.Failure("调换的预约不存在。");
        }

        var now = _clock.Now;
        if (source.VenueSlot.StartTime <= now || target.VenueSlot.StartTime <= now)
        {
            return ServiceResult<SwapRequestDto>.Failure("已开场的预约不能发起调换。");
        }

        if ((await _swaps.ListPendingByReservationAsync(source.Id, cancellationToken)).Count > 0 ||
            (await _swaps.ListPendingByReservationAsync(target.Id, cancellationToken)).Count > 0)
        {
            return ServiceResult<SwapRequestDto>.Failure("相关预约已有待确认的调换申请。");
        }

        if (await _swaps.HasPendingAsync(source.Id, target.Id, cancellationToken))
        {
            return ServiceResult<SwapRequestDto>.Failure("该调换申请已存在。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            var request = SwapRequest.Create(source, target, requesterId, now);
            await _swaps.AddAsync(request, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _auditLogs.AddAsync(
                new AuditLog(requesterId, "CreateSwapRequest", "SwapRequest", request.Id, null, "Pending", now),
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<SwapRequestDto>.Success(DtoMapper.ToDto(request), "调换申请已提交，等待对方确认。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<IReadOnlyList<SwapRequestDto>>> ListMineAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var requests = await _swaps.ListByUserAsync(userId, cancellationToken);
        return ServiceResult<IReadOnlyList<SwapRequestDto>>.Success(
            requests.Select(DtoMapper.ToDto).ToList());
    }

    public async Task<ServiceResult<SwapRequestDto>> ConfirmAsync(
        int id,
        string actorId,
        CancellationToken cancellationToken = default)
    {
        var request = await _swaps.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return ServiceResult<SwapRequestDto>.Failure("调换申请不存在。");
        }

        if (!request.IsPending)
        {
            return ServiceResult<SwapRequestDto>.Failure("该调换申请当前状态不能确认。");
        }

        var source = request.SourceReservation;
        var target = request.TargetReservation;
        if (source is null || target is null)
        {
            return ServiceResult<SwapRequestDto>.Failure("调换关联的预约不存在。");
        }

        if (!target.IsRequester(actorId))
        {
            return ServiceResult<SwapRequestDto>.Failure("只有目标预约发起人可以确认调换。");
        }

        var now = _clock.Now;
        if (source.Status != ReservationStatus.Approved || target.Status != ReservationStatus.Approved)
        {
            request.Cancel("关联预约已失效", now);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<SwapRequestDto>.Failure("关联预约已不是已通过状态，调换已失效。");
        }

        if (source.VenueSlot.StartTime <= now || target.VenueSlot.StartTime <= now)
        {
            return ServiceResult<SwapRequestDto>.Failure("已开场的预约不能调换。");
        }

        var sourceSlot = source.VenueSlot;
        var targetSlot = target.VenueSlot;
        var sourceCount = source.Participants.Count;
        var targetCount = target.Participants.Count;

        if (sourceSlot.OccupiedCount - sourceCount + targetCount > sourceSlot.Capacity)
        {
            return ServiceResult<SwapRequestDto>.Failure("源时段无法容纳对方人数，调换失败。");
        }

        if (targetSlot.OccupiedCount - targetCount + sourceCount > targetSlot.Capacity)
        {
            return ServiceResult<SwapRequestDto>.Failure("目标时段无法容纳己方人数，调换失败。");
        }

        // 仅排除即将从该时段换出的订单，仍须拦截第三张订单上的重复占位。
        foreach (var participant in source.Participants)
        {
            if (await _reservations.HasActiveSeatAsync(targetSlot.Id, participant.UserId, target.Id, cancellationToken))
            {
                return ServiceResult<SwapRequestDto>.Failure($"{participant.DisplayName} 在目标时段已有占位，调换失败。");
            }
        }

        foreach (var participant in target.Participants)
        {
            if (await _reservations.HasActiveSeatAsync(sourceSlot.Id, participant.UserId, source.Id, cancellationToken))
            {
                return ServiceResult<SwapRequestDto>.Failure($"{participant.DisplayName} 在源时段已有占位，调换失败。");
            }
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

            sourceSlot.Release(sourceCount);
            sourceSlot.Reserve(targetCount);
            targetSlot.Release(targetCount);
            targetSlot.Reserve(sourceCount);

            source.ChangeSlot(targetSlot, now);
            target.ChangeSlot(sourceSlot, now);
            request.ConfirmByTarget(actorId, now);

            await _auditLogs.AddAsync(
                new AuditLog(actorId, "ConfirmSwap", "SwapRequest", request.Id, null, "Effective", now),
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<SwapRequestDto>.Success(DtoMapper.ToDto(request), "调换已生效。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<SwapRequestDto>> RejectAsync(
        int id,
        string actorId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var request = await _swaps.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return ServiceResult<SwapRequestDto>.Failure("调换申请不存在。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            var now = _clock.Now;
            request.RejectByTarget(actorId, reason, now);
            await _auditLogs.AddAsync(
                new AuditLog(actorId, "RejectSwap", "SwapRequest", request.Id, reason, "Rejected", now),
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<SwapRequestDto>.Success(DtoMapper.ToDto(request), "调换已拒绝。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<SwapRequestDto>> WithdrawAsync(
        int id,
        string actorId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var request = await _swaps.GetByIdAsync(id, cancellationToken);
        if (request is null)
        {
            return ServiceResult<SwapRequestDto>.Failure("调换申请不存在。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            var now = _clock.Now;
            request.WithdrawByRequester(actorId, reason, now);
            await _auditLogs.AddAsync(
                new AuditLog(actorId, "WithdrawSwap", "SwapRequest", request.Id, reason, "Withdrawn", now),
                cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<SwapRequestDto>.Success(DtoMapper.ToDto(request), "调换已撤回。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<SwapRequestDto>.Failure(ex.Message);
        }
    }
}
