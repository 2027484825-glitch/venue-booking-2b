using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SM.Domain.Abstractions;
using SM.Domain.Repositories;
using SM.Infrastructure.Common;
using SM.Infrastructure.Persistence;
using SM.Infrastructure.Persistence.Repositories;

namespace SM.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var useInMemory = configuration.GetValue<bool>("Database:UseInMemory");
        if (useInMemory)
        {
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase("SmCampusBooking")
                    .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        }
        else
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "缺少连接串 ConnectionStrings:DefaultConnection，请在 user secrets 或环境变量中配置。");
            }

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));
        }

        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<IVenueSlotRepository, VenueSlotRepository>();
        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<ISwapRequestRepository, SwapRequestRepository>();
        services.AddScoped<IBookingRestrictionRepository, BookingRestrictionRepository>();
        services.AddScoped<IViolationRecordRepository, ViolationRecordRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IClock, SystemClock>();
        return services;
    }
}
