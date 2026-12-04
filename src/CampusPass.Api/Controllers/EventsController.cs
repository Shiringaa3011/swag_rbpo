using CampusPass.Api.Contracts;
using CampusPass.Api.Data;
using CampusPass.Api.Models;
using CampusPass.Api.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusPass.Api.Controllers;

/// <summary>Чтение мероприятий. Доступно без входа; автор дополнительно видит свои черновики (D-05).</summary>
[ApiController]
[Route("api/events")]
public class EventsController : ControllerBase
{
    private readonly CampusPassDbContext _db;

    public EventsController(CampusPassDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> GetPublished(
        CancellationToken cancellationToken)
    {
        var userId = HttpContext?.User.GetUserId();

        // D-05: условие в WHERE, а не фильтрация результата в памяти.
        var events = await _db.Events
            .AsNoTracking()
            .Where(e => e.State == EventState.Published
                || (userId != null && e.AuthorId == userId))
            .OrderBy(e => e.StartsAt)
            .Select(e => new EventResponse(
                e.Id,
                e.Title,
                e.Description,
                e.StartsAt,
                e.Capacity,
                e.Capacity - e.RegisteredCount))
            .ToListAsync(cancellationToken);

        return Ok(events);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventDetailsResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = HttpContext?.User.GetUserId();

        // Чужой черновик и несуществующее мероприятие дают одинаковый 404.
        var details = await _db.Events
            .AsNoTracking()
            .Where(e => e.Id == id
                && (e.State == EventState.Published
                    || (userId != null && e.AuthorId == userId)))
            .Select(e => new EventDetailsResponse(
                e.Id,
                e.Title,
                e.Description,
                e.StartsAt,
                e.Capacity,
                e.Capacity - e.RegisteredCount,
                e.State.ToString()))
            .FirstOrDefaultAsync(cancellationToken);

        return details is null ? NotFound() : Ok(details);
    }
}
