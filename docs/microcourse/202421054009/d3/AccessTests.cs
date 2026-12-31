using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SM.Application.Services;
using SM.Domain.Abstractions;
using SM.Domain.Entities;
using SM.Infrastructure;
using SM.Infrastructure.Identity;
using SM.Infrastructure.Persistence;
using Xunit;
using Xunit.Abstractions;

namespace D7Access.Tests;

public sealed class AccessTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("user1", "user3", true,  true,  null)]
    [InlineData("user2", "user3", true,  false, "仅预约发起人可以移除参与者。")]
    [InlineData("user4", "user3", false, false, "仅预约发起人可以移除参与者。")]
    [InlineData("user1", "user1", true,  false, "发起人不能移除自己。")]
    public async Task View_and_remove_have_separate_rules(
        string actor, string target, bool canView, bool canRemove, string? expectedError)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var database = Guid.NewGuid().ToString("N");
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(database)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Database:UseInMemory"] = "true" }).Build());
        services.AddIdentityInfrastructure();
        var clock = new TestClock();
        services.AddSingleton<IClock>(clock);
        services.AddScoped<ReservationService>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<ReservationService>();
        Assert.True(db.Database.IsInMemory());

        // user4 有账号，但不在这笔预约的名单里。
        foreach (var id in new[] { "user1", "user2", "user3", "user4" })
            db.Users.Add(new ApplicationUser { Id = id, UserName = id,
                NormalizedUserName = id.ToUpperInvariant(), DisplayName = id });
        var venue = new Venue("体育馆1号场", "篮球", "一层", clock.Now);
        db.Venues.Add(venue);
        await db.SaveChangesAsync();
        var slot = new VenueSlot(venue.Id, clock.Now.AddHours(3), clock.Now.AddHours(4), 3);
        db.VenueSlots.Add(slot);
        await db.SaveChangesAsync();
        var created = await service.CreateAsync(slot.Id, "user1", "user1", new[] { "user2", "user3" });
        Assert.True(created.IsSuccess, created.Error);
        var orderId = created.Data!.Id;
        db.ChangeTracker.Clear();

        var before = await db.Reservations.AsNoTracking().Include(r => r.VenueSlot).SingleAsync();
        var all = new[] { "user1", "user2", "user3" };
        Assert.Equal(all, before.Participants.Select(p => p.UserId).OrderBy(x => x));
        Assert.Equal(3, before.VenueSlot.OccupiedCount);
        var view = await service.GetAsync(orderId, actor, isAdmin: false);
        Assert.Equal(canView, view.IsSuccess);
        if (canView)
        {
            Assert.Equal(orderId, view.Data!.Id);
            Assert.Equal(all, view.Data.Participants.Select(p => p.UserId).OrderBy(x => x));
        }
        else
        {
            Assert.Null(view.Data);
            Assert.Equal("无权查看该预约。", view.Error);
        }

        // 查看被拒绝的场景同样需要单独验证写操作。
        db.ChangeTracker.Clear();
        var result = await service.RemoveParticipantAsync(orderId, actor, target);
        Assert.Equal(canRemove, result.IsSuccess);
        Assert.Equal(expectedError, result.Error);
        db.ChangeTracker.Clear();
        var after = await db.Reservations.Include(r => r.VenueSlot).SingleAsync();
        var expected = canRemove ? new[] { "user1", "user2" } : all;
        Assert.Equal(expected, after.Participants.Select(p => p.UserId).OrderBy(x => x));
        Assert.Equal(expected.Length, after.VenueSlot.OccupiedCount);
        Assert.Equal("user1", after.RequesterId);
        Assert.Equal(before.Status, after.Status);
        output.WriteLine($"{actor} -> {target}: view={view.IsSuccess}, remove={result.IsSuccess}, " +
                         $"roster={string.Join(",", expected)}, seats=3 -> {after.VenueSlot.OccupiedCount}");
    }

    private sealed class TestClock : IClock
    {
        public DateTime Now => new(2026, 12, 31, 9, 0, 0);
    }
}
