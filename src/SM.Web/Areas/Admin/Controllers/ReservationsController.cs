using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SM.Application.Interfaces;
using SM.Domain.Enums;
using SM.Web.ViewModels;

namespace SM.Web.Areas.Admin.Controllers;

public sealed class ReservationsController : AdminControllerBase
{
    private readonly IReservationService _reservations;
    private readonly IVenueService _venues;

    public ReservationsController(IReservationService reservations, IVenueService venues)
    {
        _reservations = reservations;
        _venues = venues;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        ReservationStatus? status = null,
        int? venueId = null,
        string? userId = null)
    {
        var listResult = await _reservations.AdminListAsync(status, venueId, userId);
        var venuesResult = await _venues.ListAsync(includeInactive: true);
        return View(new AdminReservationListViewModel
        {
            Reservations = listResult.Data ?? Array.Empty<SM.Application.DTOs.ReservationDto>(),
            Venues = venuesResult.Data ?? Array.Empty<SM.Application.DTOs.VenueDto>(),
            Status = status,
            VenueId = venueId,
            UserId = userId
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.GetAsync(id, adminId, isAdmin: true);
        if (!result.IsSuccess || result.Data is null)
        {
            return NotFound();
        }

        return View(new AdminReservationDetailsViewModel
        {
            Reservation = result.Data
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.ApproveAsync(id, adminId);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "预约已通过。")
            : (result.Error ?? "审批失败。");
        return RedirectToAction(nameof(Details), new { id, area = "Admin" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.RejectAsync(id, adminId, reason);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "预约已拒绝。")
            : (result.Error ?? "拒绝失败。");
        return RedirectToAction(nameof(Details), new { id, area = "Admin" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForceCancel(int id, string reason)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.ForceCancelAsync(id, adminId, reason);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "预约已强制取消。")
            : (result.Error ?? "强制取消失败。");
        return RedirectToAction(nameof(Details), new { id, area = "Admin" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _reservations.CompleteAsync(id, adminId);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "预约已完成。")
            : (result.Error ?? "标记完成失败。");
        return RedirectToAction(nameof(Details), new { id, area = "Admin" });
    }
}
