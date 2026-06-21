using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Uspeh.Api.Models;

namespace Uspeh.Api.Auth;

public interface IJwtAuthService
{
    /// <summary>Проверяет логин/пароль и выдаёт JWT-токен, либо null при неудаче.</summary>
    Task<LoginResponse?> AuthenticateAsync(LoginRequest request);

    /// <summary>Генерирует подписанный JWT для уже проверенного пользователя.</summary>
    string GenerateToken(UserAccount user, out DateTime expiresAt);
}

/// <summary>
/// Сервис авторизации по JWT. Выделен в отдельный класс (доп. задание —
/// рефакторинг архитектуры): отвечает только за выпуск/состав токена.
/// </summary>
public sealed class JwtAuthService : IJwtAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly JwtSettings _settings;

    public JwtAuthService(IUserRepository users, IPasswordHasher hasher, JwtSettings settings)
    {
        _users = users;
        _hasher = hasher;
        _settings = settings;
    }

    public async Task<LoginResponse?> AuthenticateAsync(LoginRequest request)
    {
        var user = await _users.FindByLoginAsync(request.Login);
        if (user is null || !_hasher.Verify(request.Password, user.PasswordHash))
            return null;

        string token = GenerateToken(user, out DateTime expiresAt);
        return new LoginResponse(token, user.StudentId, user.Role, expiresAt);
    }

    public string GenerateToken(UserAccount user, out DateTime expiresAt)
    {
        expiresAt = DateTime.UtcNow.AddMinutes(_settings.ExpiresMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.StudentId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.StudentId.ToString()),
            new Claim(ClaimTypes.Name, user.Login),
            new Claim(ClaimTypes.Role, user.Role),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
