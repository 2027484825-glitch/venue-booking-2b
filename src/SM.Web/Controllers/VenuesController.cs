using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SM.Application.Interfaces;
using SM.Web.ViewModels;

namespace SM.Web.Controllers;

[AllowAnonymous]
public sealed class VenuesController(IVenueService venues, IReservationService reservations) : Controller
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    [HttpGet("/courts", Order = 2)]
    [HttpGet("/Venues")]
    [HttpGet("/Venues/Index", Order = 1)]
    public async Task<IActionResult> Index(DateOnly? date, CancellationToken token)
    {
        var day = date ?? Today;
        if (!ModelState.IsValid || day < Today || day > Today.AddDays(6))
        {
            TempData["Error"] = "请选择未来七天内的日期（含今天）。";
            return RedirectToAction(nameof(Index));
        }
        var result = await venues.ListAsync(false, token);
        if (!result.IsSuccess) TempData["Error"] = result.Error;
        var cards = new List<CourtDay>();
        // 共用一个请求作用域的 DbContext，按场地顺序读取，不并行发起查询。
        foreach (var venue in result.Data ?? [])
        {
            var slots = await reservations.GetSlotsAsync(venue.Id, day.ToDateTime(TimeOnly.MinValue), token);
            if (!slots.IsSuccess) TempData["Error"] = slots.Error;
            cards.Add(new(venue, day, slots.Data ?? []));
        }
        return View(new CourtList(Today, day, cards));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, DateOnly? date, CancellationToken token, int size = 1)
    {
        var day = date ?? Today;
        if (!ModelState.IsValid || size < 1 || day < Today || day > Today.AddDays(6))
        {
            TempData["Error"] = "日期或同行人数无效，请重新选择。";
            return RedirectToAction(nameof(Index));
        }
        var venue = await venues.GetAsync(id, token);
        if (venue.Data is not { IsActive: true })
        {
            TempData["Error"] = "该场地不存在或已下架，请选择其他场地。";
            return RedirectToAction(nameof(Index), new { date = day.ToString("yyyy-MM-dd") });
        }
        var result = await reservations.GetSlotsAsync(id, day.ToDateTime(TimeOnly.MinValue), token);
        if (!result.IsSuccess) TempData["Error"] = result.Error;
        return View(new CourtDetails(Today, new(venue.Data, day, result.Data ?? []), size));
    }
}
