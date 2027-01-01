using SM.Application.Common;
using SM.Application.DTOs;
using SM.Application.Interfaces;
using SM.Domain.Abstractions;
using SM.Domain.Common;
using SM.Domain.Entities;
using SM.Domain.Enums;
using SM.Domain.Repositories;

namespace SM.Application.Services;

public sealed class ReservationService : IReservationService
{
    private readonly IReservationRepository _reservations;
    private readonly IVenueSlotRepository _slots;
    private readonly IVenueRepository _venues;
    private readonly IBookingRestrictionRepository _restrictions;
    private readonly IViolationRecordRepository _violations;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ISwapRequestRepository _swaps;
    private readonly IUserDirectory _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public ReservationService(
        IReservationRepository reservations,
        IVenueSlotRepository slots,
        IVenueRepository venues,
        IBookingRestrictionRepository restrictions,
        IViolationRecordRepository violations,
        IAuditLogRepository auditLogs,
        ISwapRequestRepository swaps,
        IUserDirectory users,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _reservations = reservations;
        _slots = slots;
        _venues = venues;
        _restrictions = restrictions;
        _violations = violations;
        _auditLogs = auditLogs;
        _swaps = swaps;
        _users = users;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<ServiceResult<IReadOnlyList<VenueSlotDto>>> GetSlotsAsync(
        int venueId,
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var slots = await _slots.ListByVenueAndDateAsync(venueId, date, cancellationToken);
        var now = _clock.Now;
        return ServiceResult<IReadOnlyList<VenueSlotDto>>.Success(
            slots.Select(s => DtoMapper.ToDto(s, now)).ToList());
    }

    public async Task<ServiceResult<VenueSlotDto>> GetSlotAsync(
        int venueSlotId,
        CancellationToken cancellationToken = default)
    {
        var slot = await _slots.GetByIdAsync(venueSlotId, cancellationToken);
        return slot is null
            ? ServiceResult<VenueSlotDto>.Failure("时段不存在。")
            : ServiceResult<VenueSlotDto>.Success(DtoMapper.ToDto(slot, _clock.Now));
    }

    public async Task<ServiceResult<ReservationDto>> CreateAsync(
        int venueSlotId,
        string currentUserId,
        string currentDisplayName,
        IReadOnlyCollection<string> participantInputs,
        CancellationToken cancellationToken = default)
    {
        var slot = await _slots.GetByIdAsync(venueSlotId, cancellationToken);
        if (slot is null)
        {
            return ServiceResult<ReservationDto>.Failure("时段不存在。");
        }

        if (slot.Venue is null || !slot.Venue.IsActive)
        {
            return ServiceResult<ReservationDto>.Failure("该场地已下架，无法预约。");
        }

        var now = _clock.Now;

        var currentRestriction = await _restrictions.GetByUserIdAsync(currentUserId, cancellationToken);
        if (currentRestriction is not null)
        {
            currentRestriction.ResetIfExpired(now);
            if (currentRestriction.IsBanned(now))
            {
                return ServiceResult<ReservationDto>.Failure(
                    $"您处于禁约期，{currentRestriction.BannedUntil:yyyy-MM-dd HH:mm} 后才能预约。");
            }
        }

        if (await _reservations.HasActiveSeatAsync(slot.Id, currentUserId, null, cancellationToken))
        {
            return ServiceResult<ReservationDto>.Failure("您在该时段已有占位，不能重复预约。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var reservation = Reservation.Create(slot, currentUserId, currentDisplayName, now);

            var seenInputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawInput in participantInputs)
            {
                if (string.IsNullOrWhiteSpace(rawInput))
                {
                    continue;
                }

                var input = rawInput.Trim();
                if (!seenInputs.Add(input))
                {
                    throw new DomainException("参与者重复。");
                }

                var user = await _users.FindByUserNameOrEmailAsync(input, cancellationToken);
                if (user is null)
                {
                    throw new DomainException($"未找到用户：{input}");
                }

                if (string.Equals(user.Id, currentUserId, StringComparison.Ordinal))
                {
                    throw new DomainException("发起人已默认在名单中，无需重复添加。");
                }

                var restriction = await _restrictions.GetByUserIdAsync(user.Id, cancellationToken);
                if (restriction is not null)
                {
                    restriction.ResetIfExpired(now);
                    if (restriction.IsBanned(now))
                    {
                        throw new DomainException($"{user.DisplayName} 处于禁约期，无法加入拼场。");
                    }
                }

                if (await _reservations.HasActiveSeatAsync(slot.Id, user.Id, null, cancellationToken))
                {
                    throw new DomainException($"{user.DisplayName} 在该时段已有占位。");
                }

                reservation.AddParticipant(user.Id, user.DisplayName, slot.Capacity, now);
            }

            // 名单全部通过后再一次性占位，避免失败的申请改变同一上下文中的余量。
            slot.Reserve(reservation.Participants.Count);
            await _reservations.AddAsync(reservation, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation), "预约已提交，等待审核。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<IReadOnlyList<ReservationDto>>> ListMineAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var reservations = await _reservations.ListByUserAsync(userId, cancellationToken);
        return ServiceResult<IReadOnlyList<ReservationDto>>.Success(
            reservations.Select(DtoMapper.ToDto).ToList());
    }

    public async Task<ServiceResult<ReservationDto>> GetAsync(
        int id,
        string currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        if (!isAdmin && !reservation.IsRequester(currentUserId) && !reservation.IsParticipant(currentUserId))
        {
            return ServiceResult<ReservationDto>.Failure("无权查看该预约。");
        }

        return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation));
    }

    public async Task<ServiceResult<ReservationDto>> CancelAsync(
        int id,
        string currentUserId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        if (!reservation.IsRequester(currentUserId))
        {
            return ServiceResult<ReservationDto>.Failure("仅预约发起人可以取消整单。");
        }

        if (!reservation.IsActive)
        {
            return ServiceResult<ReservationDto>.Failure("该预约当前状态不能取消。");
        }

        var now = _clock.Now;
        var remaining = reservation.VenueSlot.StartTime - now;
        if (remaining <= TimeSpan.Zero)
        {
            return ServiceResult<ReservationDto>.Failure("该时段已开场，无法自行取消。");
        }

        var isViolation = remaining < TimeSpan.FromHours(2);

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

            reservation.VenueSlot.Release(reservation.Participants.Count);
            reservation.Cancel(null, now);

            if (isViolation)
            {
                await RecordViolationAsync(reservation, currentUserId, now, "开场前 2 小时内取消", cancellationToken);
            }

            var pendingSwaps = await _swaps.ListPendingByReservationAsync(id, cancellationToken);
            foreach (var swap in pendingSwaps)
            {
                swap.Cancel("原预约已取消", now);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<ReservationDto>.Success(
                DtoMapper.ToDto(reservation),
                isViolation ? "已取消，本次记 1 次违约。" : "已免费取消。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<ReservationDto>> AddParticipantAsync(
        int id,
        string actorId,
        string userInput,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        if (!reservation.IsRequester(actorId))
        {
            return ServiceResult<ReservationDto>.Failure("仅预约发起人可以添加参与者。");
        }

        if (!reservation.IsActive)
        {
            return ServiceResult<ReservationDto>.Failure("该预约当前状态不能修改名单。");
        }

        var user = await _users.FindByUserNameOrEmailAsync(userInput, cancellationToken);
        if (user is null)
        {
            return ServiceResult<ReservationDto>.Failure("未找到该注册用户。");
        }

        var now = _clock.Now;
        var restriction = await _restrictions.GetByUserIdAsync(user.Id, cancellationToken);
        if (restriction is not null)
        {
            restriction.ResetIfExpired(now);
            if (restriction.IsBanned(now))
            {
                return ServiceResult<ReservationDto>.Failure($"{user.DisplayName} 处于禁约期，无法加入拼场。");
            }
        }

        if (await _reservations.HasActiveSeatAsync(reservation.VenueSlotId, user.Id, id, cancellationToken))
        {
            return ServiceResult<ReservationDto>.Failure($"{user.DisplayName} 在该时段已有占位。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

            // 其他订单也会占用该时段。先检查总余量，再修改已跟踪的名单。
            reservation.VenueSlot.EnsureCapacity(1);
            reservation.AddParticipant(user.Id, user.DisplayName, reservation.VenueSlot.Capacity, now);
            reservation.VenueSlot.Reserve(1);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation), "参与者已添加。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<ReservationDto>> RemoveParticipantAsync(
        int id,
        string actorId,
        string participantUserId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        if (!reservation.IsRequester(actorId))
        {
            return ServiceResult<ReservationDto>.Failure("仅预约发起人可以移除参与者。");
        }

        if (!reservation.IsActive)
        {
            return ServiceResult<ReservationDto>.Failure("该预约当前状态不能修改名单。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var now = _clock.Now;
            reservation.RemoveParticipant(participantUserId, actorId, now);
            reservation.VenueSlot.Release(1);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation), "参与者已移除。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<IReadOnlyList<ReservationDto>>> AdminListAsync(
        ReservationStatus? status,
        int? venueId,
        string? userId,
        CancellationToken cancellationToken = default)
    {
        var reservations = await _reservations.ListAllAsync(status, venueId, userId, cancellationToken);
        return ServiceResult<IReadOnlyList<ReservationDto>>.Success(
            reservations.Select(DtoMapper.ToDto).ToList());
    }

    public async Task<ServiceResult<ReservationDto>> ApproveAsync(
        int id,
        string adminId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            var now = _clock.Now;
            reservation.Approve(now);
            await AddAuditAsync(adminId, "ApproveReservation", id, null, now, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation), "预约已通过。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<ReservationDto>> RejectAsync(
        int id,
        string adminId,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            var now = _clock.Now;
            reservation.Reject(now);
            reservation.VenueSlot.Release(reservation.Participants.Count);
            await AddAuditAsync(adminId, "RejectReservation", id, reason, now, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation), "预约已拒绝，名额已释放。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<ReservationDto>> ForceCancelAsync(
        int id,
        string adminId,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            var now = _clock.Now;
            reservation.ForceCancel(reason, now);
            reservation.VenueSlot.Release(reservation.Participants.Count);
            await AddAuditAsync(adminId, "ForceCancelReservation", id, reason, now, cancellationToken);

            var pendingSwaps = await _swaps.ListPendingByReservationAsync(id, cancellationToken);
            foreach (var swap in pendingSwaps)
            {
                swap.Cancel("原预约已被管理员强制取消", now);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation), "预约已强制取消，名额已释放。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<ReservationDto>> CompleteAsync(
        int id,
        string adminId,
        CancellationToken cancellationToken = default)
    {
        var reservation = await _reservations.GetByIdAsync(id, cancellationToken);
        if (reservation is null)
        {
            return ServiceResult<ReservationDto>.Failure("预约不存在。");
        }

        try
        {
            await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);
            var now = _clock.Now;
            reservation.Complete(now);
            reservation.VenueSlot.Release(reservation.Participants.Count);
            await AddAuditAsync(adminId, "CompleteReservation", id, null, now, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ReservationDto>.Success(DtoMapper.ToDto(reservation), "预约已标记完成。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<ReservationDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<BookingRestrictionDto>> GetRestrictionAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var restriction = await _restrictions.GetByUserIdAsync(userId, cancellationToken);
        var now = _clock.Now;
        if (restriction is null)
        {
            return ServiceResult<BookingRestrictionDto>.Success(new BookingRestrictionDto(userId, 0, null, false));
        }

        restriction.ResetIfExpired(now);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return ServiceResult<BookingRestrictionDto>.Success(
            new BookingRestrictionDto(
                userId,
                restriction.ViolationCount,
                restriction.BannedUntil,
                restriction.IsBanned(now)));
    }

    public async Task<ServiceResult<AdminDashboardDto>> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var pending = await _reservations.CountByStatusAsync(ReservationStatus.PendingReview, cancellationToken);
        var approved = await _reservations.CountByStatusAsync(ReservationStatus.Approved, cancellationToken);
        var venues = await _venues.ListAsync(includeInactive: false, cancellationToken);
        return ServiceResult<AdminDashboardDto>.Success(new AdminDashboardDto(pending, approved, venues.Count));
    }

    private async Task RecordViolationAsync(
        Reservation reservation,
        string userId,
        DateTime now,
        string reason,
        CancellationToken cancellationToken)
    {
        var restriction = await _restrictions.GetByUserIdAsync(userId, cancellationToken);
        if (restriction is null)
        {
            restriction = new BookingRestriction(userId);
            await _restrictions.AddAsync(restriction, cancellationToken);
        }

        restriction.RecordViolation(now);
        await _violations.AddAsync(
            new ViolationRecord(userId, reservation.Id, now, reason),
            cancellationToken);
    }

    private async Task AddAuditAsync(
        string adminId,
        string action,
        int reservationId,
        string? reason,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await _auditLogs.AddAsync(
            new AuditLog(adminId, action, "Reservation", reservationId, reason, "Success", now),
            cancellationToken);
    }
}
