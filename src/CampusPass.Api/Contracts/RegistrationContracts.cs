namespace CampusPass.Api.Contracts;

public sealed record RegistrationResponse(
    Guid Id,
    Guid EventId,
    string Status,
    DateTime CreatedAt);

public sealed record MyRegistrationResponse(
    Guid Id,
    Guid EventId,
    string EventTitle,
    DateTime EventStartsAt,
    string Status,
    DateTime CreatedAt);
