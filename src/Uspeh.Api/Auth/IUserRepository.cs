using Uspeh.Api.Models;

namespace Uspeh.Api.Auth;

public interface IUserRepository
{
    Task<UserAccount?> FindByLoginAsync(string login);
}
