using System.Security.Claims;
using Uspeh.Api.Models;

namespace Uspeh.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Восстанавливает контекст пользователя из claim'ов (JWT или cookie).</summary>
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal)
    {
        var idClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? principal.FindFirst("sub")?.Value;

        if (!int.TryParse(idClaim, out int studentId))
            throw new UnauthorizedAccessException("В токене отсутствует корректный StudentId.");

        var role = principal.FindFirst(ClaimTypes.Role)?.Value ?? Roles.Student;
        return new CurrentUser(studentId, role);
    }
}
