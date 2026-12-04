using CampusPass.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusPass.Api.Data;

/// <summary>
/// Учебные данные локального стенда. Не предназначены для production.
/// Идентификаторы фиксированы, чтобы тесты и примеры запросов были воспроизводимы.
/// </summary>
public static class DemoDataSeeder
{
    public static readonly Guid AliceId = Guid.Parse("00000000-0000-0000-0000-00000000a11c");
    public static readonly Guid BobId = Guid.Parse("00000000-0000-0000-0000-0000000000b0");
    public static readonly Guid CarolId = Guid.Parse("00000000-0000-0000-0000-00000000ca01");

    public static async Task SeedAsync(
        CampusPassDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AnyAsync(cancellationToken))
        {
            db.Users.AddRange(
                new User { Id = AliceId, Login = "alice", DisplayName = "Alice (demo)" },
                new User { Id = BobId, Login = "bob", DisplayName = "Bob (demo)" },
                new User { Id = CarolId, Login = "carol", DisplayName = "Carol (demo)" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Events.AnyAsync(cancellationToken))
        {
            var utcNow = clock.GetUtcNow().UtcDateTime;
            var demo = Event.Create(
                "CampusPass Demo Workshop",
                "Demo published event for EK1.",
                utcNow.AddDays(7),
                30,
                AliceId,
                utcNow);
            demo.State = EventState.Published;
            db.Events.Add(demo);
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
