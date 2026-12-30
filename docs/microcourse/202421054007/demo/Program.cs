using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
var builder = Host.CreateDefaultBuilder(args);
builder.ConfigureWebHostDefaults(web =>
{
    web.UseUrls(args.Contains("--preview") ? "http://127.0.0.1:5282" : "http://127.0.0.1:5281");
    web.ConfigureServices(services =>
    {
        services.AddRouting();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddAuthentication(scheme).AddCookie(o =>
        {
            o.Cookie.Name = args.Contains("--preview") ? "B1.Preview" : "B1.Demo";
            o.LoginPath = "/login";
            o.AccessDeniedPath = "/denied";
        });
        services.AddAuthorization();
    });
    web.Configure(app =>
    {
        app.UseRouting();
        // 只在本机教学实验中用参数切换顺序。两条管道共享端点、策略与 Cookie。
        app.UseWhen(c => c.Request.Query["order"] == "reversed", branch =>
        {
            Observe(branch);
            branch.UseAuthorization();
            branch.UseAuthentication();
        });
        app.UseWhen(c => c.Request.Query["order"] != "reversed", branch =>
        {
            branch.UseAuthentication();
            Observe(branch);
            branch.UseAuthorization();
        });
        app.UseEndpoints(routes =>
        {
            routes.MapGet("/", () => Results.File(Path.Combine(AppContext.BaseDirectory, "index.html"), "text/html; charset=utf-8"));
            routes.MapGet("/login", () => Results.Content("""
                <!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
                <title>体育馆 · 模拟登录</title><style>body{font:16px system-ui;margin:12vh auto;max-width:400px;padding:24px;color:#14263d;background:#f5f8fc}form{border-top:4px solid #103f91;background:white;padding:26px}strong{display:block;font-size:22px;margin-bottom:24px}a{color:#1557c9;display:inline-block;margin-top:12px}</style>
                <form method="post"><strong>体育馆预约 · 请先登录</strong>
                <button style="padding:10px 16px;background:#1557c9;color:white;border:none;border-radius:5px;cursor:pointer;font:inherit;margin-right:12px">模拟学生登录</button>
                <a href="/">返回实验台</a></form></body></html>
                """, "text/html; charset=utf-8"));
            routes.MapGet("/denied", () => Results.Text("当前身份无管理员权限"));
            routes.MapPost("/login", async (HttpContext c) =>
            {
                var claims = new[] { new Claim(ClaimTypes.Name, "Student"), new Claim(ClaimTypes.Role, "Student") };
                await c.SignInAsync(scheme, new ClaimsPrincipal(new ClaimsIdentity(claims, scheme)));
                // 登录处理器可能已设置回跳响应，不能用 204 覆盖它。
                if (c.Response.StatusCode == 200) c.Response.StatusCode = 204;
                return Results.Empty;
            });
            routes.MapPost("/logout", async (HttpContext c) =>
            {
                await c.SignOutAsync(scheme);
                return Results.NoContent();
            });
            routes.MapGet("/session", (HttpContext c) => Results.Text(c.User.Identity?.Name ?? "Guest"));
            routes.MapGet("/my-bookings", (HttpContext c) =>
            {
                c.Response.Headers["X-B1-Endpoint"] = "bookings";
                return Results.Text("羽毛球馆 · 03 号场地 · 18:00 至 19:00");
            }).RequireAuthorization();
            routes.MapGet("/admin", () => Results.Text("管理后台"))
                .RequireAuthorization(policy => policy.RequireRole("Admin"));
        });
    });
});
await builder.Build().RunAsync();

static void Observe(IApplicationBuilder branch) => branch.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-B1-Before-Authorization"] = ctx.User.Identity?.Name ?? "Guest";
    ctx.Response.Headers["Cache-Control"] = "no-store";
    await next();
});
