namespace CampusPass.Api.Models;

/// <summary>
/// Учебная учётная запись. Роль не хранится: право на действие определяется
/// отношением пользователя к конкретному объекту (PROJECT.md, раздел 3).
/// </summary>
public class User
{
    public const int LoginMaxLength = 64;
    public const int DisplayNameMaxLength = 200;

    public Guid Id { get; set; }

    /// <summary>Нормализованный (нижний регистр) логин, значение заголовка X-User.</summary>
    public string Login { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;
}
