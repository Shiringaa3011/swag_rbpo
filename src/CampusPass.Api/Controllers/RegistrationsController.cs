using CampusPass.Api.Contracts;
using CampusPass.Api.Data;
using CampusPass.Api.Models;
using CampusPass.Api.Security;
using CampusPass.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusPass.Api.Controllers;

/// <summary>
/// Регистрация и отмена от имени аутентифицированного пользователя.
/// Эндпоинты не принимают идентификатор пользователя в теле или параметрах (D-01, SR-04).
/// </summary>
[ApiController]
[Authorize]
public class RegistrationsController : ControllerBase
{
    private readonly RegistrationService _registrations;
    private readonly CampusPassDbContext _db;

    public RegistrationsController(RegistrationService registrations, CampusPassDbContext db)
    {
        _registrations = registrations;
        _db = db;
    }

    [HttpPost("api/events/{eventId:guid}/registrations")]
    public async Task<IActionResult> Register(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId()!.Value;

        var result = await _registrations.RegisterAsync(eventId, userId, cancellationToken);

        return result.Outcome switch
        {
            RegisterOutcome.Created => StatusCode(
                StatusCodes.Status201Created,
                new RegistrationResponse(
                    result.Registration!.Id,
                    result.Registration.EventId,
                    result.Registration.Status.ToString(),
                    result.Registration.CreatedAt)),
            RegisterOutcome.EventNotFound => NotFound(),
            RegisterOutcome.EventNotPublished => ConflictProblem("Event is not published."),
            RegisterOutcome.EventStarted => ConflictProblem("Event has already started."),
            RegisterOutcome.AlreadyRegistered => ConflictProblem("User is already registered for this event."),
            RegisterOutcome.NoSeats => ConflictProblem("No free places left."),
            _ => throw new InvalidOperationException($"Unexpected outcome {result.Outcome}.")
        };
    }

    [HttpDelete("api/registrations/{registrationId:guid}")]
    public async Task<IActionResult> Cancel(
        Guid registrationId,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId()!.Value;

        var outcome = await _registrations.CancelAsync(registrationId, userId, cancellationToken);

        return outcome switch
        {
            CancelOutcome.Cancelled => NoContent(),
            CancelOutcome.NotFound => NotFound(),
            CancelOutcome.AlreadyCancelled => ConflictProblem("Registration is already cancelled."),
            _ => throw new InvalidOperationException($"Unexpected outcome {outcome}.")
        };
    }

    [HttpGet("api/registrations/my")]
    public async Task<ActionResult<IReadOnlyList<MyRegistrationResponse>>> GetMine(
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId()!.Value;

        var mine = await _db.Registrations
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .Join(
                _db.Events,
                r => r.EventId,
                e => e.Id,
                (r, e) => new { r, e })
            .OrderBy(x => x.e.StartsAt)
            .Select(x => new MyRegistrationResponse(
                x.r.Id,
                x.e.Id,
                x.e.Title,
                x.e.StartsAt,
                x.r.Status.ToString(),
                x.r.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(mine);
    }

    private ObjectResult ConflictProblem(string title) =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: title);
}
