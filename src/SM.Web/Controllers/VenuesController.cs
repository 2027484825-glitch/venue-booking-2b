using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SM.Application.Interfaces;
using SM.Web.ViewModels;

namespace SM.Web.Controllers;

[AllowAnonymous]
public sealed class VenuesController : Controller
{
    private readonly IVenueService _venues;
    private readonly IReservationService _reservations;

    public VenuesController(IVenueService venues, IReservationService reservations)
    {
        _venues = venues;
        _reservations = reservations;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _venues.ListAsync(includeInactive: false);
        return View(new VenueListViewModel
        {
            Venues = result.Data ?? Array.Empty<SM.Application.DTOs.VenueDto>()
        });
    }

    public async Task<IActionResult> Details(int id, DateTime? date)
    {
        var venueResult = await _venues.GetAsync(id);
        if (!venueResult.IsSuccess || venueResult.Data is null || !venueResult.Data.IsActive)
        {
            return NotFound();
        }

        var selectedDate = (date ?? DateTime.Today).Date;
        var slotsResult = await _reservations.GetSlotsAsync(id, selectedDate);
        if (!slotsResult.IsSuccess)
        {
            TempData["Error"] = slotsResult.Error;
            return View(new VenueDetailsViewModel
            {
                Venue = venueResult.Data,
                Date = selectedDate
            });
        }

        return View(new VenueDetailsViewModel
        {
            Venue = venueResult.Data,
            Date = selectedDate,
            Slots = slotsResult.Data ?? Array.Empty<SM.Application.DTOs.VenueSlotDto>()
        });
    }
}
