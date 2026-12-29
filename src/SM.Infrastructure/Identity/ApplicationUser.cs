using Microsoft.AspNetCore.Identity;

namespace SM.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
}
