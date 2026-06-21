using System.Data;

namespace Uspeh.Api.Data;

/// <summary>
/// Фабрика подключений к БД. Вынесена в интерфейс, чтобы репозитории
/// не зависели напрямую от Npgsql и легко тестировались.
/// </summary>
public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}
