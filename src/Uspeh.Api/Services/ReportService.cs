using Uspeh.Api.Models;
using Uspeh.Api.Repositories;

namespace Uspeh.Api.Services;

/// <summary>
/// Бизнес-логика отчётов и проверка доступа. Ключевое правило безопасности:
/// студент может запрашивать персональные отчёты только для своего StudentId.
/// </summary>
public sealed class ReportService : IReportService
{
    private readonly IReportRepository _repo;

    public ReportService(IReportRepository repo) => _repo = repo;

    public Task<IReadOnlyList<StudentAverageScore>> GetStudentAverageScoresAsync()
        => _repo.GetStudentAverageScoresAsync();

    public Task<IReadOnlyList<GroupAverageScore>> GetGroupAverageScoresAsync()
        => _repo.GetGroupAverageScoresAsync();

    public Task<IReadOnlyList<HardestQuestion>> GetHardestQuestionsAsync(int top = 10)
        => _repo.GetHardestQuestionsAsync(NormalizeTop(top));

    public Task<IReadOnlyList<HourlyActivity>> GetHourlyActivityAsync()
        => _repo.GetHourlyActivityAsync();

    public Task<IReadOnlyList<TestPassRate>> GetTestPassRatesAsync(int passScore = 60)
        => _repo.GetTestPassRatesAsync(passScore);

    public Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardAsync(int top = 10)
        => _repo.GetLeaderboardAsync(NormalizeTop(top));

    public Task<IReadOnlyList<StudentAttemptRow>> GetStudentAttemptsAsync(int studentId, CurrentUser current)
    {
        EnsureCanAccess(studentId, current);
        return _repo.GetStudentAttemptsAsync(studentId);
    }

    public Task<StudentVsGroup?> GetStudentVsGroupAsync(int studentId, CurrentUser current)
    {
        EnsureCanAccess(studentId, current);
        return _repo.GetStudentVsGroupAsync(studentId);
    }

    /// <summary>
    /// Разрешает доступ, если запрашивается собственный StudentId либо
    /// пользователь — преподаватель. Иначе бросает исключение.
    /// </summary>
    public static void EnsureCanAccess(int requestedStudentId, CurrentUser current)
    {
        if (current.IsTeacher || current.StudentId == requestedStudentId)
            return;

        throw new UnauthorizedAccessException(
            $"Студент {current.StudentId} не может запрашивать отчёты для StudentId={requestedStudentId}.");
    }

    private static int NormalizeTop(int top) => top is < 1 or > 100 ? 10 : top;
}
