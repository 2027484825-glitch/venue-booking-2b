using SM.Application.DTOs;

namespace SM.Web.ViewModels;

public record CourtDay(VenueDto Venue, DateOnly Day, IReadOnlyList<VenueSlotDto> Slots)
{
    public IEnumerable<VenueSlotDto> Open => Slots.Where(s => !s.IsStarted && !s.IsFull);
    public int DailyCapacity => Slots.Sum(s => s.Capacity);
    public int Remaining => Open.Sum(s => s.Remaining);
    public int Maximum => Slots.Select(s => s.Capacity).DefaultIfEmpty().Max();
    public string Limit => Slots.Count == 0 ? "暂无排期" : Slots.All(s => s.Capacity == Slots[0].Capacity)
        ? $"每场 {Maximum} 人" : $"每场 {Slots.Min(s => s.Capacity)}–{Maximum} 人";
    public static string ImageFor(string type, int id) => type switch
    {
        "篮球" => id % 2 == 0 ? "basket2" : "basket",
        "羽毛球" => id % 2 == 0 ? "shuttle2" : "shuttle",
        "网球" => "tennis",
        "乒乓球" => "ping",
        _ => "shuttle2"
    };
    public string Image => ImageFor(Venue.Type, Venue.Id);
}
public record CourtList(DateOnly Today, DateOnly Selected, IReadOnlyList<CourtDay> Courts);
public record DateStrip(DateOnly Today, DateOnly Selected, int? CourtId = null);
public record CourtDetails(DateOnly Today, CourtDay Court, int Size);
