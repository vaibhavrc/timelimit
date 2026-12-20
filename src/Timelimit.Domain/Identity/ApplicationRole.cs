using Microsoft.AspNetCore.Identity;

namespace Timelimit.Domain.Identity;

public class ApplicationRole : IdentityRole<Guid>
{
    public string? Description { get; set; }
}
