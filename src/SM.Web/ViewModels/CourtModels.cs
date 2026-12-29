namespace SM.Web.ViewModels;

public record Venue(int Id, string Name, string Sport, string Location, int Capacity, string Image,
    string Format = "单打或双打");
public record Slot(int Hour, int Left, bool Past)
{
    public bool Open => !Past && Left > 0;
    public string Range => $"{Hour:00}:00 – {Hour + 1:00}:00";
}
public record CourtDay(Venue Venue, DateOnly Day, IReadOnlyList<Slot> Slots)
{
    public int Available => Slots.Count(s => s.Open);
    public int DailyCapacity => Slots.Count * Venue.Capacity;
    public int Remaining => Slots.Where(s => s.Open).Sum(s => s.Left);
}
public record CourtList(DateOnly Today, DateOnly Selected, IReadOnlyList<CourtDay> Courts);
public record DateStrip(DateOnly Today, DateOnly Selected, int? CourtId = null);
public record CourtDetails(DateOnly Today, CourtDay Court);
public record Member(string Id, string Name);
public record BookingForm(CourtDay Court, Slot Slot, Member Owner, IReadOnlyList<Member> Options,
    string[] People, bool Checked);

// 页面只依赖只读数据，正式适配器调用 Application，不直接引用 EF。
public interface ICourtCatalog
{
    DateOnly Today { get; }
    IReadOnlyList<CourtDay> List(DateOnly day);
    Member Current { get; }
    IReadOnlyList<Member> Teammates { get; }
}
