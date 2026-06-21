namespace Uspeh.Api.Models;

// ---- Справочные / результирующие модели отчётов ----

/// <summary>Отчёт 1: средний балл и количество попыток по каждому студенту.</summary>
public sealed record StudentAverageScore(
    int StudentId,
    string FullName,
    string GroupName,
    int AttemptsCount,
    double AverageScore);

/// <summary>Отчёт 2: средний балл по группам.</summary>
public sealed record GroupAverageScore(
    int GroupId,
    string GroupName,
    int StudentsCount,
    int AttemptsCount,
    double AverageScore);

/// <summary>Отчёт 3: детальная история прохождений конкретного студента.</summary>
public sealed record StudentAttemptRow(
    int AttemptId,
    string TestTitle,
    DateTime StartedAt,
    DateTime? FinishedAt,
    int Score,
    int QuestionsCount,
    int CorrectCount);

/// <summary>Отчёт 4: вопросы с самым низким процентом правильных ответов.</summary>
public sealed record HardestQuestion(
    int QuestionId,
    string TestTitle,
    string QuestionText,
    int AnswersCount,
    int CorrectCount,
    double CorrectPercent);

/// <summary>Отчёт 5: сравнение студента со средним по его группе.</summary>
public sealed record StudentVsGroup(
    int StudentId,
    string FullName,
    string GroupName,
    double StudentAverage,
    double GroupAverage,
    double Difference);

/// <summary>Отчёт 6: распределение активности (попыток) по часам суток.</summary>
public sealed record HourlyActivity(
    int Hour,
    int AttemptsCount);

/// <summary>Отчёт 7: процент успешных прохождений по каждому тесту.</summary>
public sealed record TestPassRate(
    int TestId,
    string TestTitle,
    int AttemptsCount,
    int PassedCount,
    double PassRatePercent);

/// <summary>Отчёт 8: рейтинг (leaderboard) студентов по среднему баллу.</summary>
public sealed record LeaderboardRow(
    int Rank,
    int StudentId,
    string FullName,
    string GroupName,
    double AverageScore);
