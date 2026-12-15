using Microsoft.AspNetCore.Identity;

namespace Sorghum.Infrastructure;

public class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public bool MustChangePassword { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
