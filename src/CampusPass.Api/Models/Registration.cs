namespace CampusPass.Api.Models;

public enum RegistrationStatus
{
    Active,
    Cancelled
}

public class Registration
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public Guid UserId { get; set; }
    public RegistrationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }

    public static Registration Create(Guid eventId, Guid userId, DateTime utcNow) =>
        new()
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = userId,
            Status = RegistrationStatus.Active,
            CreatedAt = utcNow
        };
}
