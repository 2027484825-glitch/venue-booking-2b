namespace SM.Domain.Abstractions;

public interface IUserDirectory
{
    Task<UserInfo?> FindByIdAsync(string userId, CancellationToken cancellationToken = default);

    Task<UserInfo?> FindByUserNameOrEmailAsync(string input, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserInfo>> SearchAsync(string query, CancellationToken cancellationToken = default);
}
