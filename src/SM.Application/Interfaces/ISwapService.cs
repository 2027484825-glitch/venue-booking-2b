using SM.Application.Common;
using SM.Application.DTOs;

namespace SM.Application.Interfaces;

public interface ISwapService
{
    Task<ServiceResult<SwapRequestDto>> CreateAsync(
        int sourceReservationId,
        int targetReservationId,
        string requesterId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<IReadOnlyList<SwapRequestDto>>> ListMineAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SwapRequestDto>> ConfirmAsync(
        int id,
        string actorId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SwapRequestDto>> RejectAsync(
        int id,
        string actorId,
        string? reason,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<SwapRequestDto>> WithdrawAsync(
        int id,
        string actorId,
        string? reason,
        CancellationToken cancellationToken = default);
}
