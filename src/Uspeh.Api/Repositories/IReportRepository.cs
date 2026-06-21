using Uspeh.Api.Models;

namespace Uspeh.Api.Repositories;

/// <summary>
/// Доступ к данным для отчётов. Весь SQL (Dapper) сосредоточен здесь;
/// бизнес-логика и авторизация — в <see cref="Services.IReportService"/>.
/// Интерфейс позволяет мокать слой данных в unit-тестах.
/// </summary>
public interface IReportRepository
{
    Task<IReadOnlyList<StudentAverageScore>> GetStudentAverageScoresAsync();
    Task<IReadOnlyList<GroupAverageScore>> GetGroupAverageScoresAsync();
    Task<IReadOnlyList<StudentAttemptRow>> GetStudentAttemptsAsync(int studentId);
    Task<IReadOnlyList<HardestQuestion>> GetHardestQuestionsAsync(int top);
    Task<StudentVsGroup?> GetStudentVsGroupAsync(int studentId);
    Task<IReadOnlyList<HourlyActivity>> GetHourlyActivityAsync();
    Task<IReadOnlyList<TestPassRate>> GetTestPassRatesAsync(int passScore);
    Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardAsync(int top);
}
