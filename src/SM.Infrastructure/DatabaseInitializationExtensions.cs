using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SM.Infrastructure.Identity;
using SM.Infrastructure.Persistence;

namespace SM.Infrastructure;

public static class DatabaseInitializationExtensions
{
    /// <summary>迁移/建库、初始化场地时段与测试账号。放在 Infrastructure，避免 Web 直接引用 EF Core。</summary>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (db.Database.IsRelational())
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await db.Database.EnsureCreatedAsync(cancellationToken);
        }

        await DbInitializer.SeedAsync(db, cancellationToken);
        await IdentitySeeder.SeedAsync(scope.ServiceProvider, configuration, cancellationToken);
    }
}
