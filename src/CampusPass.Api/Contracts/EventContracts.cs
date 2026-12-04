using System.ComponentModel.DataAnnotations;
using CampusPass.Api.Models;

namespace CampusPass.Api.Contracts;

/// <summary>
/// Тело создания и редактирования мероприятия. Намеренно не содержит
/// идентификатора автора и состояния: их определяет сервер (D-01, D-05).
/// </summary>
public sealed class EventInput
{
    [Required]
    [StringLength(Event.TitleMaxLength, MinimumLength = 1)]
    public string Title { get; init; } = string.Empty;

    [StringLength(Event.DescriptionMaxLength)]
    public string Description { get; init; } = string.Empty;

    /// <summary>Время начала с указанием смещения, например 2027-01-15T10:00:00Z.</summary>
    public DateTime StartsAt { get; init; }

    public int Capacity { get; init; }
}

public sealed record EventDetailsResponse(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAt,
    int Capacity,
    int FreePlaces,
    string State);

public sealed record ParticipantResponse(
    Guid RegistrationId,
    Guid UserId,
    string DisplayName,
    DateTime RegisteredAt);
