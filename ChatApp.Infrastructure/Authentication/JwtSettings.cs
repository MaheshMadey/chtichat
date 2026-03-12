namespace ChatApp.Infrastructure.Authentication;

/// <summary>
/// Strongly-typed JWT configuration.
/// 
/// WHY NOT JUST READ STRINGS FROM IConfiguration?
/// - Type safety: compiler catches typos. "Jwt:Secre" wouldn't compile.
/// - Intellisense support in the IDE.
/// - Options pattern is the ASP.NET Core standard for configuration.
/// - At FAANG, config errors cause outages. Strongly-typed config prevents them.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationInMinutes { get; set; }
}
