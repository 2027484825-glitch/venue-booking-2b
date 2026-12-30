using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SM.Domain.Abstractions;

namespace SM.Infrastructure.Identity;

public sealed class UserDirectory : IUserDirectory
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserDirectory(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<UserInfo?> FindByIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user is null ? null : ToInfo(user);
    }

    public async Task<UserInfo?> FindByUserNameOrEmailAsync(
        string input,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var trimmed = input.Trim();
        var user = await _userManager.FindByNameAsync(trimmed) ?? await _userManager.FindByEmailAsync(trimmed);
        return user is null ? null : ToInfo(user);
    }

    public async Task<IReadOnlyList<UserInfo>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var q = (query ?? string.Empty).Trim();
        var users = await _userManager.Users
            .Where(u => q == string.Empty ||
                        u.UserName!.Contains(q) ||
                        u.Email!.Contains(q) ||
                        u.DisplayName.Contains(q))
            .OrderBy(u => u.UserName)
            .Take(20)
            .ToListAsync(cancellationToken);

        return users.Select(ToInfo).ToList();
    }

    private static UserInfo ToInfo(ApplicationUser user) =>
        new(user.Id, user.UserName ?? string.Empty, user.DisplayName, user.Email ?? string.Empty);
}
