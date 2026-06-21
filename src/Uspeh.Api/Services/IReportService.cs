using Uspeh.Api.Models;

namespace Uspeh.Api.Services;

public interface IReportService
{
    // Общие отчёты (доступны преподавателю; студентам — агрегаты без приватных деталей)
    Task<IReadOnlyList<StudentAverageScore>> GetStudentAverageScoresAsync();
    Task<IReadOnlyList<GroupAverageScore>> GetGroupAverageScoresAsync();
    Task<IReadOnlyList<HardestQuestion>> GetHardestQuestionsAsync(int top = 10);
    Task<IReadOnlyList<HourlyActivity>> GetHourlyActivityAsync();
    Task<IReadOnlyList<TestPassRate>> GetTestPassRatesAsync(int passScore = 60);
    Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardAsync(int top = 10);

    // Персональные отчёты: студент видит только свой StudentId, преподаватель — любой
    Task<IReadOnlyList<StudentAttemptRow>> GetStudentAttemptsAsync(int studentId, CurrentUser current);
    Task<StudentVsGroup?> GetStudentVsGroupAsync(int studentId, CurrentUser current);
}
