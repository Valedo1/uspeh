namespace Uspeh.Api.Models;

/// <summary>Запись о пользователе из таблицы students (с хешем пароля).</summary>
public sealed record UserAccount(
    int StudentId,
    string Login,
    string PasswordHash,
    string Role,
    string FullName);

/// <summary>Тело запроса на вход.</summary>
public sealed record LoginRequest(string Login, string Password);

/// <summary>Ответ на успешный вход по JWT.</summary>
public sealed record LoginResponse(string Token, int StudentId, string Role, DateTime ExpiresAt);

/// <summary>
/// Контекст текущего пользователя, восстановленный из токена / cookie.
/// Используется для проверки "студент видит только свой StudentId".
/// </summary>
public sealed record CurrentUser(int StudentId, string Role)
{
    public bool IsTeacher => string.Equals(Role, Roles.Teacher, StringComparison.OrdinalIgnoreCase);
}

public static class Roles
{
    public const string Student = "Student";
    public const string Teacher = "Teacher";
}
