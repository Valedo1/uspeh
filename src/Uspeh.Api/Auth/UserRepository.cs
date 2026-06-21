using Dapper;
using Uspeh.Api.Data;
using Uspeh.Api.Models;

namespace Uspeh.Api.Auth;

public sealed class UserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _factory;

    public UserRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<UserAccount?> FindByLoginAsync(string login)
    {
        const string sql = @"
            SELECT id          AS StudentId,
                   login        AS Login,
                   password_hash AS PasswordHash,
                   role         AS Role,
                   full_name    AS FullName
            FROM students
            WHERE login = @login;";

        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<UserAccount>(sql, new { login });
    }
}
