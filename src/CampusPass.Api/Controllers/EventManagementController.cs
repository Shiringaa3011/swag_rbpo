using CampusPass.Api.Contracts;
using CampusPass.Api.Data;
using CampusPass.Api.Models;
using CampusPass.Api.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusPass.Api.Controllers;

/// <summary>
/// Действия организатора над собственными мероприятиями (SR-01, SR-02).
/// Каждый запрос к БД сразу ограничен автором (D-02); чужой объект
/// неотличим от несуществующего: 404.
/// </summary>
[ApiController]
[Authorize]
[Route("api/events")]
public class EventManagementController : ControllerBase
{
    private readonly CampusPassDbContext _db;
    private readonly TimeProvider _clock;

    public EventManagementController(CampusPassDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] EventInput input,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId()!.Value;

        if (!TryGetStartsAtUtc(input, out var startsAt, out var timeError))
            return timeError!;

        Event created;
        try
        {
            created = Event.Create(
                input.Title,
                input.Description,
                startsAt,
                input.Capacity,
                userId,
                _clock.GetUtcNow().UtcDateTime);
        }
        catch (ArgumentException ex)
        {
            return ValidationFailure(ex);
        }

        _db.Events.Add(created);
        await _db.SaveChangesAsync(cancellationToken);

        return Created($"/api/events/{created.Id}", ToDetails(created));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] EventInput input,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId()!.Value;

        if (!TryGetStartsAtUtc(input, out var startsAt, out var timeError))
            return timeError!;

        try
        {
            Event.EnsureValid(
                input.Title,
                input.Description,
                startsAt,
                input.Capacity,
                _clock.GetUtcNow().UtcDateTime);
        }
        catch (ArgumentException ex)
        {
            return ValidationFailure(ex);
        }

        var title = input.Title.Trim();
        var description = (input.Description ?? string.Empty).Trim();
        var capacity = input.Capacity;

        // Один UPDATE: владелец и «вместимость не меньше числа регистраций»
        // проверяются атомарно вместе с записью.
        var updated = await _db.Events
            .Where(e => e.Id == id
                && e.AuthorId == userId
                && e.RegisteredCount <= capacity)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(e => e.Title, title)
                    .SetProperty(e => e.Description, description)
                    .SetProperty(e => e.StartsAt, startsAt)
                    .SetProperty(e => e.Capacity, capacity),
                cancellationToken);

        if (updated == 0)
        {
            var owned = await _db.Events.AnyAsync(
                e => e.Id == id && e.AuthorId == userId,
                cancellationToken);

            return owned
                ? Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Capacity is lower than the number of active registrations.")
                : NotFound();
        }

        var current = await _db.Events
            .AsNoTracking()
            .FirstAsync(e => e.Id == id, cancellationToken);

        return Ok(ToDetails(current));
    }

    /// <summary>Публикация идемпотентна: повторный вызов для опубликованного мероприятия возвращает 200.</summary>
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId()!.Value;

        var target = await _db.Events
            .FirstOrDefaultAsync(e => e.Id == id && e.AuthorId == userId, cancellationToken);

        if (target is null)
            return NotFound();

        if (target.State == EventState.Draft)
        {
            if (target.StartsAt <= _clock.GetUtcNow().UtcDateTime)
            {
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Event start time is no longer in the future; edit the event before publishing.");
            }

            target.State = EventState.Published;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Ok(ToDetails(target));
    }

    /// <summary>Список активных регистраций: только автору мероприятия (SR-02).</summary>
    [HttpGet("{id:guid}/registrations")]
    public async Task<ActionResult<IReadOnlyList<ParticipantResponse>>> GetParticipants(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId()!.Value;

        var owned = await _db.Events.AnyAsync(
            e => e.Id == id && e.AuthorId == userId,
            cancellationToken);

        if (!owned)
            return NotFound();

        var participants = await _db.Registrations
            .AsNoTracking()
            .Where(r => r.EventId == id && r.Status == RegistrationStatus.Active)
            .Join(
                _db.Users,
                r => r.UserId,
                u => u.Id,
                (r, u) => new { r, u })
            .OrderBy(x => x.r.CreatedAt)
            .Select(x => new ParticipantResponse(
                x.r.Id,
                x.u.Id,
                x.u.DisplayName,
                x.r.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(participants);
    }

    private static EventDetailsResponse ToDetails(Event e) =>
        new(
            e.Id,
            e.Title,
            e.Description,
            e.StartsAt,
            e.Capacity,
            e.Capacity - e.RegisteredCount,
            e.State.ToString());

    /// <summary>Npgsql принимает для timestamptz только DateTime с Kind=Utc.</summary>
    private bool TryGetStartsAtUtc(
        EventInput input,
        out DateTime startsAtUtc,
        out IActionResult? error)
    {
        error = null;
        startsAtUtc = default;

        switch (input.StartsAt.Kind)
        {
            case DateTimeKind.Utc:
                startsAtUtc = input.StartsAt;
                return true;
            case DateTimeKind.Local:
                startsAtUtc = input.StartsAt.ToUniversalTime();
                return true;
            default:
                error = ValidationFailure(
                    nameof(input.StartsAt),
                    "StartsAt must include a UTC offset, e.g. 2027-01-15T10:00:00Z.");
                return false;
        }
    }

    private IActionResult ValidationFailure(ArgumentException ex) =>
        ValidationFailure(ex.ParamName ?? "request", ex.Message);

    private IActionResult ValidationFailure(string field, string message) =>
        ValidationProblem(new ValidationProblemDetails(
            new Dictionary<string, string[]> { [field] = new[] { message } }));
}
