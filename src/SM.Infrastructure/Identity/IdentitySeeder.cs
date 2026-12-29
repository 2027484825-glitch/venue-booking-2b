using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SM.Domain.Constants;

namespace SM.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:Enabled"))
        {
            return;
        }

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { RoleNames.Admin, RoleNames.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"创建角色 {role} 失败：{string.Join("；", roleResult.Errors.Select(e => e.Description))}");
                }
            }
        }

        var adminPassword = configuration["Seed:AdminPassword"];
        var userPassword = configuration["Seed:UserPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword) || string.IsNullOrWhiteSpace(userPassword))
        {
            throw new InvalidOperationException(
                "请通过 user secrets 或环境变量配置 Seed:AdminPassword 与 Seed:UserPassword。");
        }

        await EnsureUserAsync(userManager, "admin@campus.local", "管理员", RoleNames.Admin, adminPassword);
        await EnsureUserAsync(userManager, "user1@campus.local", "测试用户1", RoleNames.User, userPassword);
        await EnsureUserAsync(userManager, "user2@campus.local", "测试用户2", RoleNames.User, userPassword);
        await EnsureUserAsync(userManager, "user3@campus.local", "测试用户3", RoleNames.User, userPassword);
        await EnsureUserAsync(userManager, "user4@campus.local", "测试用户4", RoleNames.User, userPassword);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string userName,
        string displayName,
        string role,
        string password)
    {
        var user = await userManager.FindByNameAsync(userName);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = userName,
                Email = userName,
                EmailConfirmed = true,
                DisplayName = displayName
            };
            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"创建用户 {userName} 失败：{string.Join("；", createResult.Errors.Select(e => e.Description))}");
            }
        }
        else if (string.IsNullOrWhiteSpace(user.DisplayName))
        {
            user.DisplayName = displayName;
            var updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"更新用户 {userName} 失败：{string.Join("；", updateResult.Errors.Select(e => e.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"给用户 {userName} 添加角色 {role} 失败：{string.Join("；", roleResult.Errors.Select(e => e.Description))}");
            }
        }
    }
}
