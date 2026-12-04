namespace CampusPass.Api.Models;

public enum EventState
{
    Draft,
    Published
}

public class Event
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 5000;

    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public int Capacity { get; set; }
    public int RegisteredCount { get; set; }
    public Guid AuthorId { get; set; }
    public EventState State { get; set; }

    /// <summary>
    /// Проверяет инварианты полей мероприятия (PROJECT.md): непустое название,
    /// положительная вместимость, начало строго в будущем.
    /// Используется и при создании, и при редактировании.
    /// </summary>
    public static void EnsureValid(
        string title,
        string description,
        DateTime startsAt,
        int capacity,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Event title is required.", nameof(title));
        if (title.Trim().Length > TitleMaxLength)
            throw new ArgumentException(
                $"Event title must not exceed {TitleMaxLength} characters.",
                nameof(title));
        if ((description ?? string.Empty).Trim().Length > DescriptionMaxLength)
            throw new ArgumentException(
                $"Event description must not exceed {DescriptionMaxLength} characters.",
                nameof(description));
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                "Event capacity must be positive.");
        if (startsAt <= utcNow)
            throw new ArgumentOutOfRangeException(
                nameof(startsAt),
                "Event start time must be in the future.");
    }

    public static Event Create(
        string title,
        string description,
        DateTime startsAt,
        int capacity,
        Guid authorId,
        DateTime utcNow)
    {
        EnsureValid(title, description, startsAt, capacity, utcNow);

        return new Event
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = (description ?? string.Empty).Trim(),
            StartsAt = startsAt,
            Capacity = capacity,
            RegisteredCount = 0,
            AuthorId = authorId,
            State = EventState.Draft
        };
    }
}
