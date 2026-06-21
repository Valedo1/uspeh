using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Uspeh.Api.Auth;
using Uspeh.Api.Models;

namespace Uspeh.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IJwtAuthService _jwt;
    private readonly ICookieAuthService _cookie;

    public AuthController(IJwtAuthService jwt, ICookieAuthService cookie)
    {
        _jwt = jwt;
        _cookie = cookie;
    }

    /// <summary>Вход по JWT. Возвращает токен для заголовка Authorization: Bearer.</summary>
    [HttpPost("login")]
    public async Task<IActionResult> LoginJwt([FromBody] LoginRequest request)
    {
        var result = await _jwt.AuthenticateAsync(request);
        if (result is null)
            return Unauthorized(new { message = "Неверный логин или пароль" });

        return Ok(result);
    }

    /// <summary>Вход по Cookie. Сохраняет сессионный ключ в защищённой cookie.</summary>
    [HttpPost("login-cookie")]
    public async Task<IActionResult> LoginCookie([FromBody] LoginRequest request)
    {
        var principal = await _cookie.AuthenticateAsync(request);
        if (principal is null)
            return Unauthorized(new { message = "Неверный логин или пароль" });

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true });

        var user = principal.ToCurrentUser();
        return Ok(new { message = "Вход выполнен", studentId = user.StudentId, role = user.Role });
    }

    /// <summary>Выход: удаление cookie-сессии.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { message = "Выход выполнен" });
    }
}
