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
    public async Task<IActionResult> Create(int slotId, int size = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var restriction = await _reservations.GetRestrictionAsync(userId);
        if (restriction.Data?.IsBanned == true)
        {
            TempData["Error"] = $"您处于禁约期，{restriction.Data.BannedUntil:yyyy-MM-dd HH:mm} 后才能预约。";
            return RedirectToAction(nameof(My));
        }

        var slotResult = await _reservations.GetSlotAsync(slotId);
        if (!slotResult.IsSuccess || slotResult.Data is null)
        {
            TempData["Error"] = slotResult.Error ?? "时段不存在。";
            return RedirectToAction("Index", "Venues");
        }

        var slot = slotResult.Data;
        if (!ModelState.IsValid || size < 1 || slot.IsStarted || slot.Remaining < size)
        {
            var validSize = ModelState.IsValid && size > 0;
            TempData["Error"] = !validSize ? "同行人数无效，请重选。" : slot.IsStarted ? "已开场，请重新选时。"
                : $"本次需要 {size} 人，当前仅余 {slot.Remaining} 人，请重新选时。";
            return RedirectToAction("Details", "Venues", new { id = slot.VenueId,
                date = slot.StartTime.ToString("yyyy-MM-dd"), size = validSize ? size : 1 });
        }
        return View(new ReservationCreateViewModel
        {
            VenueSlotId = slotId,
            People = Enumerable.Repeat<string?>("", size - 1).ToList(),
            Slot = slot
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VenueSlotId,People,ParticipantsInput")] ReservationCreateViewModel model)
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

        var slot = slotResult.Data;
        model.Slot = slot;
        if (model.ParticipantsInput is not null)
        {
            model.People.AddRange(model.ParticipantsInput.Split(new char[] {',', ';', '\n', '\r', '，', '；'},
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }
        var inputs = model.People.Select(p => p?.Trim() ?? "").ToArray();
        if (slot.IsStarted || inputs.Length + 1 > slot.Remaining)
            ModelState.AddModelError("", slot.IsStarted ? "时段已开场，请重新选时。" : $"需要 {inputs.Length + 1} 人，当前仅余 {slot.Remaining} 人，请调整名单或重新选时。");
        if (inputs.Any(p => p.Length is 0 or > 256))
            ModelState.AddModelError("", "每行需填写一名参与成员的用户名或邮箱，最多 256 个字符。");
        if (inputs.Distinct(StringComparer.OrdinalIgnoreCase).Count() != inputs.Length)
            ModelState.AddModelError("", "同一位参与成员不能重复添加。");
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userInfo = await _users.FindByIdAsync(userId);
        var displayName = userInfo?.DisplayName ?? User.Identity?.Name ?? "用户";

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
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ParticipantInfo(string? input, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return BadRequest(new { message = "请输入用户名或邮箱。" });
        }

        var user = await _users.FindByUserNameOrEmailAsync(input.Trim(), token);
        if (user is null)
        {
            return NotFound(new { message = "未找到已注册成员，请检查用户名或邮箱。" });
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.Equals(user.Id, currentUserId, StringComparison.Ordinal))
        {
            return Conflict(new { message = "发起人已自动计入名单，无需再次添加。" });
        }

        return Json(new { displayName = user.DisplayName, userName = user.UserName });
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
