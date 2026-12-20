using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Authentication.Options;

public class OpenIddictSettings
{
    public const string SectionName = "Authentication:OpenIddict";

    public string Issuer { get; set; } = "https://localhost:7002/";
    public string AngularClientId { get; set; } = AuthConstants.Clients.AngularSpa;
    public string[] AngularRedirectUris { get; set; } = ["http://localhost:4200/auth/callback"];
    public string[] AngularPostLogoutRedirectUris { get; set; } = ["http://localhost:4200"];
}
