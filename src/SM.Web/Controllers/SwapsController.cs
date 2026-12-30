using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SM.Application.DTOs;
using SM.Application.Interfaces;
using SM.Domain.Enums;
using SM.Web.ViewModels;

namespace SM.Web.Controllers;

[Authorize]
public sealed class SwapsController : Controller
{
    private readonly ISwapService _swaps;
    private readonly IReservationService _reservations;

    public SwapsController(ISwapService swaps, IReservationService reservations)
    {
        _swaps = swaps;
        _reservations = reservations;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? sourceReservationId = null)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var model = await BuildCreateModelAsync(userId, sourceReservationId ?? 0);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SwapCreateViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildCreateModelAsync(userId, model.SourceReservationId));
        }

        var result = await _swaps.CreateAsync(model.SourceReservationId, model.TargetReservationId, userId);
        if (result.IsSuccess)
        {
            TempData["Success"] = result.Message ?? "调换申请已提交。";
            return RedirectToAction(nameof(My));
        }

        ModelState.AddModelError(string.Empty, result.Error ?? "调换申请提交失败。");
        model.MyReservations = (await BuildCreateModelAsync(userId, model.SourceReservationId)).MyReservations;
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

        var result = await _swaps.ListMineAsync(userId);
        return View(new SwapMyViewModel
        {
            Requests = result.Data ?? Array.Empty<SwapRequestDto>(),
            CurrentUserId = userId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _swaps.ConfirmAsync(id, userId);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "调换已生效。")
            : (result.Error ?? "确认调换失败。");
        return RedirectToAction(nameof(My));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _swaps.RejectAsync(id, userId, reason);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "调换已拒绝。")
            : (result.Error ?? "拒绝调换失败。");
        return RedirectToAction(nameof(My));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(int id, string? reason)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var result = await _swaps.WithdrawAsync(id, userId, reason);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "调换已撤回。")
            : (result.Error ?? "撤回调换失败。");
        return RedirectToAction(nameof(My));
    }

    private async Task<SwapCreateViewModel> BuildCreateModelAsync(string userId, int sourceReservationId)
    {
        var result = await _reservations.ListMineAsync(userId);
        var approved = (result.Data ?? Array.Empty<ReservationDto>())
            .Where(r => r.Status == ReservationStatus.Approved)
            .ToList();
        return new SwapCreateViewModel
        {
            MyReservations = approved,
            SourceReservationId = sourceReservationId
        };
    }
}
