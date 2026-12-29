using Microsoft.AspNetCore.Mvc;
using SM.Application.DTOs;
using SM.Application.Interfaces;
using SM.Web.ViewModels;

namespace SM.Web.Areas.Admin.Controllers;

public sealed class DashboardController : AdminControllerBase
{
    private readonly IReservationService _reservations;

    public DashboardController(IReservationService reservations)
    {
        _reservations = reservations;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _reservations.GetDashboardAsync();
        return View(new AdminDashboardViewModel
        {
            Dashboard = result.Data ?? new AdminDashboardDto(0, 0, 0)
        });
    }
}
