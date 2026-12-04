using System.Security.Claims;
using System.Text.Encodings.Web;
using CampusPass.Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CampusPass.Api.Security;

/// <summary>
/// Учебная аутентификация (модель S07): личность задаётся заголовком X-User,
/// но принимается только если логин есть в серверном справочнике users.
/// Идентификатор пользователя попадает в HttpContext.User из справочника,
/// а не из данных запроса (D-01). Реальные пароли и сессии здесь не реализованы.
/// </summary>
public sealed class TrainingIdentityHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "TrainingIdentity";
    public const string HeaderName = "X-User";

    private readonly CampusPassDbContext _db;

    public TrainingIdentityHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        CampusPassDbContext db)
        : base(options, logger, encoder)
    {
        _db = db;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var values))
        {
            // Заголовка нет: запрос анонимный. Защищённые маршруты вернут 401.
            return AuthenticateResult.NoResult();
        }

        if (values.Count != 1)
            return AuthenticateResult.Fail("Exactly one X-User header is expected.");

        var login = (values[0] ?? string.Empty).Trim().ToLowerInvariant();
        if (login.Length == 0)
            return AuthenticateResult.Fail("X-User header is empty.");

        var user = await _db.Users
            .AsNoTracking()
            .Where(u => u.Login == login)
            .Select(u => new { u.Id, u.Login })
            .FirstOrDefaultAsync(Context.RequestAborted);

        if (user is null)
            return AuthenticateResult.Fail("Unknown identity.");

        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Login)
            },
            SchemeName);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return AuthenticateResult.Success(ticket);
    }
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>Идентификатор действующего пользователя или null для анонимного запроса.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal? principal)
    {
        var value = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
