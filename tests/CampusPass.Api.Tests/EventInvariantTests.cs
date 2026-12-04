using System.Security.Claims;
using CampusPass.Api.Models;
using CampusPass.Api.Security;
using Xunit;

namespace CampusPass.Api.Tests;

public sealed class EventInvariantTests
{
    private static readonly DateTime UtcNow =
        new(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void EnsureValid_RejectsTooLongTitle()
    {
        var title = new string('a', Event.TitleMaxLength + 1);

        Assert.Throws<ArgumentException>(() =>
            Event.EnsureValid(title, "d", UtcNow.AddDays(1), 10, UtcNow));
    }

    [Fact]
    public void EnsureValid_AcceptsBoundaryValues()
    {
        var title = new string('a', Event.TitleMaxLength);

        Event.EnsureValid(title, string.Empty, UtcNow.AddTicks(1), 1, UtcNow);
    }

    [Fact]
    public void GetUserId_ReturnsNullForAnonymousAndMalformedClaim()
    {
        Assert.Null(((ClaimsPrincipal?)null).GetUserId());
        Assert.Null(new ClaimsPrincipal(new ClaimsIdentity()).GetUserId());

        var malformed = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, "not-a-guid") }, "test"));
        Assert.Null(malformed.GetUserId());
    }

    [Fact]
    public void GetUserId_ReturnsIdFromNameIdentifierClaim()
    {
        var id = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, id.ToString()) }, "test"));

        Assert.Equal(id, principal.GetUserId());
    }
}
