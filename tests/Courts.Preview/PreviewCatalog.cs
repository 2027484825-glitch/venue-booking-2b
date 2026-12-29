using SM.Web.ViewModels;

namespace SM.Web.Preview;

public class PreviewCatalog : ICourtCatalog
{
    private readonly DateTime now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).DateTime;
    public DateOnly Today => DateOnly.FromDateTime(now);
    public Member Current => new("S00", "体验同学");
    public IReadOnlyList<Member> Teammates { get; } = Enumerable.Range(1, Venues.Max(v => v.Capacity))
        .Select(i => new Member($"S{i:00}", $"队友 {i:00}")).ToArray();

    private static readonly Venue[] Venues = [
        new(1,"羽毛球馆 01 号场","羽毛球","体育中心 · 一层东区",4,"shuttle"),
        new(2,"室内篮球全场","篮球","综合体育馆 · 二层",12,"basket","5 对 5，另有 2 人轮换"),
        new(3,"红土网球场","网球","东操场 · 南侧",4,"tennis"),
        new(4,"乒乓球室 03 号台","乒乓球","体育中心 · 二层西区",4,"ping"),
        new(5,"羽毛球馆 02 号场","羽毛球","体育中心 · 一层西区",4,"shuttle2"),
        new(6,"室外篮球半场","篮球","西操场 · 北侧",8,"basket2","3 对 3，另有 2 人轮换")
    ];

    public IReadOnlyList<CourtDay> List(DateOnly day) => Venues.Select(v => new CourtDay(v, day,
        Enumerable.Range(8, 14).Select(hour => {
            // 早间可整队预约，晚高峰满员；其余场次按日期和场地模拟拼场余量。
            var left = hour switch {
                8 => v.Capacity,
                18 => 0,
                19 => 1,
                _ => (day.DayNumber + v.Id + hour) % (v.Capacity + 1)
            };
            return new Slot(hour, left, day.ToDateTime(new TimeOnly(hour, 0)) <= now);
        }).ToArray())).ToArray();
}
