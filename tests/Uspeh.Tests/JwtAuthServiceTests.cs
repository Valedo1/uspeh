using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Moq;
using Uspeh.Api.Auth;
using Uspeh.Api.Models;
using Xunit;

namespace Uspeh.Tests;

public class JwtAuthServiceTests
{
    private readonly PasswordHasher _hasher = new();
    private readonly JwtSettings _settings = new()
    {
        Issuer = "Uspeh",
        Audience = "UspehClients",
        Key = "test-signing-key-test-signing-key-32chars!",
        ExpiresMinutes = 60
    };

    private (JwtAuthService svc, Mock<IUserRepository> users) Build(UserAccount? account)
    {
        var users = new Mock<IUserRepository>();
        users.Setup(u => u.FindByLoginAsync(It.IsAny<string>()))
             .ReturnsAsync(account);
        return (new JwtAuthService(users.Object, _hasher, _settings), users);
    }

    private UserAccount MakeUser(int id = 5, string role = Roles.Student)
        => new(id, "student5", _hasher.Hash("password"), role, "Тестов Т.Т.");

    [Fact]
    public async Task Authenticate_ValidCredentials_ReturnsToken()
    {
        var (svc, _) = Build(MakeUser());

        var result = await svc.AuthenticateAsync(new LoginRequest("student5", "password"));

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result!.Token));
        Assert.Equal(5, result.StudentId);
    }

    [Fact]
    public async Task Authenticate_WrongPassword_ReturnsNull()
    {
        var (svc, _) = Build(MakeUser());

        var result = await svc.AuthenticateAsync(new LoginRequest("student5", "WRONG"));

        Assert.Null(result);
    }

    [Fact]
    public async Task Authenticate_UnknownUser_ReturnsNull()
    {
        var (svc, _) = Build(account: null);

        var result = await svc.AuthenticateAsync(new LoginRequest("ghost", "password"));

        Assert.Null(result);
    }

    [Fact]
    public void GenerateToken_ContainsStudentIdAndRoleClaims()
    {
        var (svc, _) = Build(MakeUser(id: 11, role: Roles.Teacher));

        var token = svc.GenerateToken(MakeUser(id: 11, role: Roles.Teacher), out var expires);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("11", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal(Roles.Teacher, jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.True(expires > DateTime.UtcNow);
    }
}
