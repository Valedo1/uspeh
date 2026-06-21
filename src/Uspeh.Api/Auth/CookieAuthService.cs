using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Uspeh.Api.Models;

namespace Uspeh.Api.Auth;

public interface ICookieAuthService
{
    /// <summary>
    /// Проверяет логин/пароль и возвращает <see cref="ClaimsPrincipal"/>,
    /// который контроллер кладёт в cookie через SignInAsync. Null при неудаче.
    /// </summary>
    Task<ClaimsPrincipal?> AuthenticateAsync(LoginRequest request);
}

/// <summary>
/// Сервис авторизации по Cookie. Выделен в отдельный класс (доп. задание —
/// рефакторинг архитектуры): формирует identity для cookie-сессии.
/// </summary>
public sealed class CookieAuthService : ICookieAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;

    public CookieAuthService(IUserRepository users, IPasswordHasher hasher)
    {
        _users = users;
        _hasher = hasher;
    }

    public async Task<ClaimsPrincipal?> AuthenticateAsync(LoginRequest request)
    {
        var user = await _users.FindByLoginAsync(request.Login);
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            return null;

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.StudentId.ToString()),
            new Claim(ClaimTypes.Name, user.Login),
            new Claim(ClaimTypes.Role, user.Role),
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
