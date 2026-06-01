using Microsoft.AspNetCore.Identity;

namespace WebApp_SignalR2025.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string DisplayName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
    }
}
