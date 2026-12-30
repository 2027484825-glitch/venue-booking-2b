using SM.Application.Common.Security;
using SM.Application.Interfaces;
using SM.Application.Services;
using SM.Domain.Constants;
using SM.Infrastructure;
using SM.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddControllersWithViews();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddIdentityInfrastructure();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.RequireAdmin, policy =>
        policy.RequireRole(RoleNames.Admin));
});

builder.Services.AddScoped<IVenueService, VenueService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<ISwapService, SwapService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

await app.Services.InitializeDatabaseAsync(app.Configuration);

app.Run();

public partial class Program
{
}
