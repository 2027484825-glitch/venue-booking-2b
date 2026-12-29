using SM.Application.Common;
using SM.Application.DTOs;

namespace SM.Application.Interfaces;

public interface IVenueService
{
    Task<ServiceResult<IReadOnlyList<VenueDto>>> ListAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<VenueDto>> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<VenueDto>> CreateAsync(
        string name,
        string type,
        string location,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<VenueDto>> UpdateAsync(
        int id,
        string name,
        string type,
        string location,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> ToggleActiveAsync(int id, CancellationToken cancellationToken = default);
}
