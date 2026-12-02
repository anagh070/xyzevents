namespace EventManagement.Infrastructure.Auth;

public class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "EventManagement.Api";
    public string Audience { get; set; } = "EventManagement.Web";
    public int ExpiryMinutes { get; set; } = 480;
}
