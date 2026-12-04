using CampusPass.Api.Data;
using CampusPass.Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CampusPass.Api.Services;

public enum RegisterOutcome
{
    Created,
    EventNotFound,
    EventNotPublished,
    EventStarted,
    AlreadyRegistered,
    NoSeats
}

public enum CancelOutcome
{
    Cancelled,
    NotFound,
    AlreadyCancelled
}

public sealed record RegisterResult(RegisterOutcome Outcome, Registration? Registration = null);

/// <summary>
/// Регистрация и отмена. Все проверки, от которых зависят SR-03…SR-07,
/// выполняются запросами к БД, а не сравнением в памяти (D-02, D-03, D-04, D-05).
/// Сервис рассчитан на PostgreSQL: использует транзакции и ExecuteUpdate.
/// </summary>
public sealed class RegistrationService
{
    private readonly CampusPassDbContext _db;
    private readonly TimeProvider _clock;

    public RegistrationService(CampusPassDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<RegisterResult> RegisterAsync(
        Guid eventId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow().UtcDateTime;

        // D-05: чужой черновик неотличим от несуществующего мероприятия;
        // автору собственный черновик виден, но регистрация на него запрещена.
        var target = await _db.Events
            .AsNoTracking()
            .Where(e => e.Id == eventId
                && (e.State == EventState.Published || e.AuthorId == userId))
            .Select(e => new { e.State, e.StartsAt })
            .FirstOrDefaultAsync(cancellationToken);

        if (target is null)
            return new RegisterResult(RegisterOutcome.EventNotFound);
        if (target.State != EventState.Published)
            return new RegisterResult(RegisterOutcome.EventNotPublished);
        if (target.StartsAt <= now)
            return new RegisterResult(RegisterOutcome.EventStarted);

        // Быстрый понятный отказ; окончательную гарантию даёт индекс D-04.
        var alreadyRegistered = await _db.Registrations.AnyAsync(
            r => r.EventId == eventId
                && r.UserId == userId
                && r.Status == RegistrationStatus.Active,
            cancellationToken);
        if (alreadyRegistered)
            return new RegisterResult(RegisterOutcome.AlreadyRegistered);

        // Выход без CommitAsync откатывает транзакцию при Dispose.
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        // D-03: проверка вместимости и резервирование места — один условный UPDATE.
        var reserved = await _db.Events
            .Where(e => e.Id == eventId
                && e.State == EventState.Published
                && e.RegisteredCount < e.Capacity)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(e => e.RegisteredCount, e => e.RegisteredCount + 1),
                cancellationToken);

        if (reserved == 0)
            return new RegisterResult(RegisterOutcome.NoSeats);

        var registration = Registration.Create(eventId, userId, now);
        _db.Registrations.Add(registration);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // D-04: параллельный дубликат; откат вернёт зарезервированное место.
            _db.Entry(registration).State = EntityState.Detached;
            return new RegisterResult(RegisterOutcome.AlreadyRegistered);
        }

        await transaction.CommitAsync(cancellationToken);
        return new RegisterResult(RegisterOutcome.Created, registration);
    }

    public async Task<CancelOutcome> CancelAsync(
        Guid registrationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var now = (DateTime?)_clock.GetUtcNow().UtcDateTime;

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        // D-02: запрос сразу ограничен владельцем регистрации.
        var cancelled = await _db.Registrations
            .Where(r => r.Id == registrationId
                && r.UserId == userId
                && r.Status == RegistrationStatus.Active)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(r => r.Status, RegistrationStatus.Cancelled)
                    .SetProperty(r => r.CancelledAt, now),
                cancellationToken);

        if (cancelled == 0)
        {
            var owned = await _db.Registrations.AnyAsync(
                r => r.Id == registrationId && r.UserId == userId,
                cancellationToken);
            return owned ? CancelOutcome.AlreadyCancelled : CancelOutcome.NotFound;
        }

        var eventId = await _db.Registrations
            .Where(r => r.Id == registrationId)
            .Select(r => r.EventId)
            .SingleAsync(cancellationToken);

        await _db.Events
            .Where(e => e.Id == eventId && e.RegisteredCount > 0)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(e => e.RegisteredCount, e => e.RegisteredCount - 1),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return CancelOutcome.Cancelled;
    }
}
