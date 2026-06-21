using Dapper;
using Uspeh.Api.Data;
using Uspeh.Api.Models;

namespace Uspeh.Api.Repositories;

/// <summary>
/// Реализация отчётов на чистом SQL через Dapper поверх PostgreSQL.
/// Важно: типы колонок приводятся к типам record-моделей (::int для счётчиков,
/// ::float8 для средних/процентов), т.к. Dapper мапит позиционные record'ы
/// строго по совпадению типов конструктора.
/// </summary>
public sealed class ReportRepository : IReportRepository
{
    private readonly IDbConnectionFactory _factory;

    public ReportRepository(IDbConnectionFactory factory) => _factory = factory;

    // Отчёт 1: средний балл по каждому студенту
    public async Task<IReadOnlyList<StudentAverageScore>> GetStudentAverageScoresAsync()
    {
        const string sql = @"
            SELECT s.id                       AS StudentId,
                   s.full_name                AS FullName,
                   g.name                     AS GroupName,
                   COUNT(a.id)::int           AS AttemptsCount,
                   COALESCE(ROUND(AVG(a.score)::numeric, 2), 0)::float8 AS AverageScore
            FROM students s
            JOIN groups g       ON g.id = s.group_id
            LEFT JOIN test_attempts a ON a.student_id = s.id AND a.finished_at IS NOT NULL
            GROUP BY s.id, s.full_name, g.name
            ORDER BY AverageScore DESC, s.full_name;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<StudentAverageScore>(sql)).AsList();
    }

    // Отчёт 2: средний балл по группам
    public async Task<IReadOnlyList<GroupAverageScore>> GetGroupAverageScoresAsync()
    {
        const string sql = @"
            SELECT g.id                          AS GroupId,
                   g.name                        AS GroupName,
                   COUNT(DISTINCT s.id)::int     AS StudentsCount,
                   COUNT(a.id)::int              AS AttemptsCount,
                   COALESCE(ROUND(AVG(a.score)::numeric, 2), 0)::float8 AS AverageScore
            FROM groups g
            LEFT JOIN students s      ON s.group_id = g.id
            LEFT JOIN test_attempts a ON a.student_id = s.id AND a.finished_at IS NOT NULL
            GROUP BY g.id, g.name
            ORDER BY AverageScore DESC, g.name;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<GroupAverageScore>(sql)).AsList();
    }

    // Отчёт 3: история прохождений конкретного студента
    public async Task<IReadOnlyList<StudentAttemptRow>> GetStudentAttemptsAsync(int studentId)
    {
        const string sql = @"
            SELECT a.id          AS AttemptId,
                   t.title       AS TestTitle,
                   a.started_at  AS StartedAt,
                   a.finished_at AS FinishedAt,
                   a.score       AS Score,
                   COUNT(ans.id)::int AS QuestionsCount,
                   (COUNT(ans.id) FILTER (WHERE ans.is_correct))::int AS CorrectCount
            FROM test_attempts a
            JOIN tests t       ON t.id = a.test_id
            LEFT JOIN answers ans ON ans.attempt_id = a.id
            WHERE a.student_id = @studentId
            GROUP BY a.id, t.title, a.started_at, a.finished_at, a.score
            ORDER BY a.started_at DESC;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<StudentAttemptRow>(sql, new { studentId })).AsList();
    }

    // Отчёт 4 (доп.): топ вопросов с самым низким % правильных ответов
    public async Task<IReadOnlyList<HardestQuestion>> GetHardestQuestionsAsync(int top)
    {
        const string sql = @"
            SELECT q.id              AS QuestionId,
                   t.title           AS TestTitle,
                   q.text            AS QuestionText,
                   COUNT(ans.id)::int AS AnswersCount,
                   (COUNT(ans.id) FILTER (WHERE ans.is_correct))::int AS CorrectCount,
                   ROUND(100.0 * COUNT(ans.id) FILTER (WHERE ans.is_correct)
                         / NULLIF(COUNT(ans.id), 0), 2)::float8 AS CorrectPercent
            FROM questions q
            JOIN tests t     ON t.id = q.test_id
            JOIN answers ans ON ans.question_id = q.id
            GROUP BY q.id, t.title, q.text
            HAVING COUNT(ans.id) > 0
            ORDER BY CorrectPercent ASC, AnswersCount DESC
            LIMIT @top;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<HardestQuestion>(sql, new { top })).AsList();
    }

    // Отчёт 5 (доп.): сравнение студента со средним по группе
    public async Task<StudentVsGroup?> GetStudentVsGroupAsync(int studentId)
    {
        const string sql = @"
            WITH student_avg AS (
                SELECT s.id, s.full_name, s.group_id,
                       AVG(a.score) AS avg_score
                FROM students s
                LEFT JOIN test_attempts a ON a.student_id = s.id AND a.finished_at IS NOT NULL
                WHERE s.id = @studentId
                GROUP BY s.id, s.full_name, s.group_id
            ),
            group_avg AS (
                SELECT s.group_id, AVG(a.score) AS avg_score
                FROM students s
                JOIN test_attempts a ON a.student_id = s.id AND a.finished_at IS NOT NULL
                WHERE s.group_id = (SELECT group_id FROM student_avg)
                GROUP BY s.group_id
            )
            SELECT sa.id                                   AS StudentId,
                   sa.full_name                            AS FullName,
                   g.name                                  AS GroupName,
                   COALESCE(ROUND(sa.avg_score::numeric, 2), 0)::float8 AS StudentAverage,
                   COALESCE(ROUND(ga.avg_score::numeric, 2), 0)::float8 AS GroupAverage,
                   COALESCE(ROUND((sa.avg_score - ga.avg_score)::numeric, 2), 0)::float8 AS Difference
            FROM student_avg sa
            JOIN groups g     ON g.id = sa.group_id
            LEFT JOIN group_avg ga ON ga.group_id = sa.group_id;";

        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<StudentVsGroup>(sql, new { studentId });
    }

    // Отчёт 6 (доп.): распределение активности по часам суток
    public async Task<IReadOnlyList<HourlyActivity>> GetHourlyActivityAsync()
    {
        const string sql = @"
            SELECT EXTRACT(HOUR FROM started_at)::int AS Hour,
                   COUNT(*)::int                      AS AttemptsCount
            FROM test_attempts
            GROUP BY EXTRACT(HOUR FROM started_at)
            ORDER BY Hour;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<HourlyActivity>(sql)).AsList();
    }

    // Отчёт 7: процент успешных прохождений по каждому тесту
    public async Task<IReadOnlyList<TestPassRate>> GetTestPassRatesAsync(int passScore)
    {
        const string sql = @"
            SELECT t.id            AS TestId,
                   t.title         AS TestTitle,
                   COUNT(a.id)::int AS AttemptsCount,
                   (COUNT(a.id) FILTER (WHERE a.score >= @passScore))::int AS PassedCount,
                   COALESCE(ROUND(100.0 * COUNT(a.id) FILTER (WHERE a.score >= @passScore)
                         / NULLIF(COUNT(a.id), 0), 2), 0)::float8 AS PassRatePercent
            FROM tests t
            LEFT JOIN test_attempts a ON a.test_id = t.id AND a.finished_at IS NOT NULL
            GROUP BY t.id, t.title
            ORDER BY PassRatePercent DESC, t.title;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<TestPassRate>(sql, new { passScore })).AsList();
    }

    // Отчёт 8: рейтинг студентов по среднему баллу
    public async Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardAsync(int top)
    {
        const string sql = @"
            SELECT (ROW_NUMBER() OVER (ORDER BY AVG(a.score) DESC))::int AS Rank,
                   s.id        AS StudentId,
                   s.full_name AS FullName,
                   g.name      AS GroupName,
                   ROUND(AVG(a.score)::numeric, 2)::float8 AS AverageScore
            FROM students s
            JOIN groups g       ON g.id = s.group_id
            JOIN test_attempts a ON a.student_id = s.id AND a.finished_at IS NOT NULL
            GROUP BY s.id, s.full_name, g.name
            ORDER BY AverageScore DESC
            LIMIT @top;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<LeaderboardRow>(sql, new { top })).AsList();
    }
}
