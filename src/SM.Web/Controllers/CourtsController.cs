using Microsoft.AspNetCore.Mvc;
using SM.Web.ViewModels;

namespace SM.Web.Controllers;

[Route("courts")]
public class CourtsController(ICourtCatalog catalog) : Controller
{
    private bool InRange(DateOnly date) => date >= catalog.Today && date <= catalog.Today.AddDays(6);

    [HttpGet("")]
    public IActionResult Index(DateOnly? day)
    {
        // 晚间默认选下一个还有时段的日期，仍可手动查看今天。
        var date = day ?? catalog.Today;
        if (!InRange(date) || !ModelState.IsValid) return RedirectToAction(nameof(Index));
        var courts = catalog.List(date);
        if (!day.HasValue && !courts.Any(c => c.Available > 0))
        {
            date = date.AddDays(1);
            courts = catalog.List(date);
        }
        return View(new CourtList(catalog.Today, date, courts));
    }

    [HttpGet("{id:int}")]
    public IActionResult Details(int id, DateOnly day)
    {
        if (!InRange(day)) return RedirectToAction(nameof(Index));
        var court = catalog.List(day).FirstOrDefault(c => c.Venue.Id == id);
        return court is null ? NotFound() : View(new CourtDetails(catalog.Today, court));
    }

    [HttpGet("{id:int}/book")]
    public IActionResult Book(int id, DateOnly day, int? hour) => ShowForm(id, day, hour, [], false);

    [HttpPost("{id:int}/book"), ValidateAntiForgeryToken]
    public IActionResult Check(int id, DateOnly day, int? hour, [FromForm] string[] people)
        => ShowForm(id, day, hour, people, true);

    private IActionResult ShowForm(int id, DateOnly day, int? hour, string[] people, bool check)
    {
        if (!InRange(day)) return RedirectToAction(nameof(Index));
        var court = catalog.List(day).FirstOrDefault(c => c.Venue.Id == id);
        if (court is null) return NotFound();
        var slot = court.Slots.FirstOrDefault(s => s.Hour == hour);
        if (slot?.Open != true)
        {
            ViewData["Problem"] = "该时段已满、已开始或不存在，请重新选择。";
            return View("Details", new CourtDetails(catalog.Today, court));
        }
        if (people.Length >= slot.Left)
            ModelState.AddModelError("", $"人数超过本时段剩余的 {slot.Left} 个名额（含发起人），请减少队友或更换时段。");
        if (people.Any(p => p == catalog.Current.Id || !catalog.Teammates.Any(t => t.Id == p)))
            ModelState.AddModelError("", "请选择有效的注册队友，不能添加发起人。");
        if (people.Distinct().Count() != people.Length)
            ModelState.AddModelError("", "同一名队友只能添加一次。");
        return View("Book", new BookingForm(court, slot, catalog.Current, catalog.Teammates,
            people.Take(court.Venue.Capacity).ToArray(), check && ModelState.IsValid));
    }

    [HttpGet("mine")]
    public IActionResult Mine() => View("Records", false);
    [HttpGet("swaps")]
    public IActionResult Swaps() => View("Records", true);
}
