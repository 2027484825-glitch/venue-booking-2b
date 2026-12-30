using Microsoft.EntityFrameworkCore;
using SM.Domain.Entities;

namespace SM.Infrastructure.Persistence;

public static class DbInitializer
{
    private static readonly (string Name, string Type, string Location, int Capacity)[] SeedVenues =
    {
        ("体育馆1号场", "篮球", "体育馆一层", 3),
        ("体育馆2号场", "篮球", "体育馆一层", 1),
        ("羽毛球馆", "羽毛球", "体育馆二层", 4)
    };

    public static async Task SeedAsync(
        ApplicationDbContext db,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.Now;
        var windowStart = now.Date;
        var windowEnd = windowStart.AddDays(7);
        foreach (var seed in SeedVenues)
        {
            var venue = await db.Venues.FirstOrDefaultAsync(v => v.Name == seed.Name, cancellationToken);
            if (venue is null)
            {
                venue = new Venue(seed.Name, seed.Type, seed.Location, now);
                await db.Venues.AddAsync(venue, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            }

            var existingStarts = await db.VenueSlots
                .Where(s => s.VenueId == venue.Id &&
                            s.StartTime >= windowStart && s.StartTime < windowEnd)
                .Select(s => s.StartTime)
                .ToListAsync(cancellationToken);
            var existingSet = existingStarts.ToHashSet();

            var slots = new List<VenueSlot>();
            for (var date = windowStart; date < windowEnd; date = date.AddDays(1))
            {
                for (var hour = 8; hour < 22; hour++)
                {
                    var start = date.AddHours(hour);
                    if (existingSet.Contains(start))
                    {
                        continue;
                    }

                    slots.Add(new VenueSlot(venue.Id, start, start.AddHours(1), seed.Capacity));
                }
            }

            if (slots.Count > 0)
            {
                await db.VenueSlots.AddRangeAsync(slots, cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
