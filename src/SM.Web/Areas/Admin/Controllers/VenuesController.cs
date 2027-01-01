using Microsoft.AspNetCore.Mvc;
using SM.Application.Interfaces;
using SM.Web.ViewModels;

namespace SM.Web.Areas.Admin.Controllers;

public sealed class VenuesController : AdminControllerBase
{
    private readonly IVenueService _venues;

    public VenuesController(IVenueService venues)
    {
        _venues = venues;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var result = await _venues.ListAsync(includeInactive: true);
        return View(new VenueListViewModel
        {
            Venues = result.Data ?? Array.Empty<SM.Application.DTOs.VenueDto>()
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new VenueFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VenueFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _venues.CreateAsync(model.Name, model.Type, model.Location);
        if (result.IsSuccess)
        {
            TempData["Success"] = result.Message ?? "场地已新增。";
            return RedirectToAction(nameof(Index), new { area = "Admin" });
        }

        ModelState.AddModelError(string.Empty, result.Error ?? "新增场地失败。");
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _venues.GetAsync(id);
        if (!result.IsSuccess || result.Data is null)
        {
            return NotFound();
        }

        return View(new VenueFormViewModel
        {
            Id = result.Data.Id,
            Name = result.Data.Name,
            Type = result.Data.Type,
            Location = result.Data.Location
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VenueFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        var result = await _venues.UpdateAsync(id, model.Name, model.Type, model.Location);
        if (result.IsSuccess)
        {
            TempData["Success"] = result.Message ?? "场地已更新。";
            return RedirectToAction(nameof(Index), new { area = "Admin" });
        }

        ModelState.AddModelError(string.Empty, result.Error ?? "更新场地失败。");
        model.Id = id;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var result = await _venues.ToggleActiveAsync(id);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess
            ? (result.Message ?? "场地状态已更新。")
            : (result.Error ?? "更新场地状态失败。");
        return RedirectToAction(nameof(Index), new { area = "Admin" });
    }
}
