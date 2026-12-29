using SM.Application.Common;
using SM.Application.DTOs;
using SM.Application.Interfaces;
using SM.Domain.Abstractions;
using SM.Domain.Common;
using SM.Domain.Entities;
using SM.Domain.Repositories;

namespace SM.Application.Services;

public sealed class VenueService : IVenueService
{
    private readonly IVenueRepository _venues;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public VenueService(IVenueRepository venues, IUnitOfWork unitOfWork, IClock clock)
    {
        _venues = venues;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<ServiceResult<IReadOnlyList<VenueDto>>> ListAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        var venues = await _venues.ListAsync(includeInactive, cancellationToken);
        return ServiceResult<IReadOnlyList<VenueDto>>.Success(
            venues.Select(DtoMapper.ToDto).ToList());
    }

    public async Task<ServiceResult<VenueDto>> GetAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var venue = await _venues.GetByIdAsync(id, cancellationToken);
        return venue is null
            ? ServiceResult<VenueDto>.Failure("场地不存在。")
            : ServiceResult<VenueDto>.Success(DtoMapper.ToDto(venue));
    }

    public async Task<ServiceResult<VenueDto>> CreateAsync(
        string name,
        string type,
        string location,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var venue = new Venue(name, type, location, _clock.Now);
            await _venues.AddAsync(venue, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<VenueDto>.Success(DtoMapper.ToDto(venue), "场地已新增。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<VenueDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<VenueDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult<VenueDto>> UpdateAsync(
        int id,
        string name,
        string type,
        string location,
        CancellationToken cancellationToken = default)
    {
        var venue = await _venues.GetByIdAsync(id, cancellationToken);
        if (venue is null)
        {
            return ServiceResult<VenueDto>.Failure("场地不存在。");
        }

        try
        {
            venue.Update(name, type, location);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<VenueDto>.Success(DtoMapper.ToDto(venue), "场地已更新。");
        }
        catch (DomainException ex)
        {
            return ServiceResult<VenueDto>.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult<VenueDto>.Failure(ex.Message);
        }
    }

    public async Task<ServiceResult> ToggleActiveAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var venue = await _venues.GetByIdAsync(id, cancellationToken);
        if (venue is null)
        {
            return ServiceResult.Failure("场地不存在。");
        }

        try
        {
            if (venue.IsActive)
            {
                venue.Deactivate();
            }
            else
            {
                venue.Activate();
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult.Success(venue.IsActive ? "场地已上架。" : "场地已下架。");
        }
        catch (DomainException ex)
        {
            return ServiceResult.Failure(ex.Message);
        }
        catch (ConcurrencyConflictException ex)
        {
            return ServiceResult.Failure(ex.Message);
        }
    }
}
