using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SM.Application.Interfaces;
using SM.Domain.Abstractions;
using SM.Web.ViewModels;

namespace SM.Web.Controllers;

[Authorize]
public sealed class ReservationsController : Controller
{
    private readonly IReservationService _reservations;
    private readonly IUserDirectory _users;

    public ReservationsController(IReservationService reservations, IUserDirectory users)
    {
        _reservations = reservations;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int slotId)
    {
        var slotResult = await _reservations.GetSlotAsync(slotId);
        if (!slotResult.IsSuccess || slotResult.Data is null)
        {
            TempData["Error"] = slotResult.Error ?? "时段不存在。";
            return RedirectToAction("Index", "Venues");
        }

        return View(new ReservationCreateViewModel
        {
            VenueSlotId = slotId,
            Slot = slotResult.Data
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReservationCreateViewModel model)
    {
        var slotResult = await _reservations.GetSlotAsync(model.VenueSlotId);
        if (!slotResult.IsSuccess || slotResult.Data is null)
        {
            TempData["Error"] = slotResult.Error ?? "时段不存在。";
            return RedirectToAction("Index", "Venues");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            model.Slot = slotResult.Data;
            return View(model);
        }

        var userInfo = await _users.FindByIdAsync(userId);
        var displayName = userInfo?.DisplayName ?? User.Identity?.Name ?? "用户";
        var inputs = (model.ParticipantsInput ?? string.Empty)
            .Split(new[] { ',', ';', '\n', '\r', '，' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .ToList();

        var result = await _reservations.CreateAsync(
            model.VenueSlotId,
            userId,
            displayName,
            inputs);

        if (result.IsSuccess)
        {
            TempData["Success"] = result.Message ?? "预约已提交。";
            return RedirectToAction(nameof(My));
        }

        ModelState.AddModelError(string.Empty, result.Error ?? "预约提交失败。");
        model.Slot = slotResult.Data;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> My()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _reservations.ListMineAsync(userId);
        var restriction = await _reservations.GetRestrictionAsync(userId);
        return View(new ReservationMyViewModel
        {
            Reservations = result.Data ?? Array.Empty<SM.Application.DTOs.ReservationDto>(),
            CurrentUserId = userId,
            Restriction = restriction.Data
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _reservations.GetAsync(id, userId, isAdmin: false);
        if (!result.IsSuccess || result.Data is null)
        {
            if (result.Error == "无权查看该预约。")
            {
                return Forbid();
            }

            return NotFound();
        }

        return View(new ReservationDetailsViewModel
        {
            Reservation = result.Data,
            CurrentUserId = userId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _reservations.CancelAsync(id, userId);
        if (result.IsSuccess)
        {
            TempData["Success"] = result.Message ?? "预约已取消。";
        }
        else
        {
            TempData["Error"] = result.Error ?? "取消预约失败。";
        }

        return RedirectToAction(nameof(My));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddParticipant(int id, string userInput)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _reservations.AddParticipantAsync(id, userId, userInput ?? string.Empty);
        if (result.IsSuccess)
        {
            TempData["Success"] = result.Message ?? "参与者已添加。";
        }
        else
        {
            TempData["Error"] = result.Error ?? "添加参与者失败。";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveParticipant(int id, string participantUserId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _reservations.RemoveParticipantAsync(id, userId, participantUserId ?? string.Empty);
        if (result.IsSuccess)
        {
            TempData["Success"] = result.Message ?? "参与者已移除。";
        }
        else
        {
            TempData["Error"] = result.Error ?? "移除参与者失败。";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
