using Dapper;
using Uspeh.Api.Auth;

namespace Uspeh.Api.Data;

/// <summary>
/// Создаёт схему и наполняет БД демонстрационными данными, чтобы все отчёты
/// сразу возвращали осмысленный результат на защите. Запускается при старте,
/// если в конфигурации Database:AutoInit = true.
/// Пароль всех демо-учёток: "password".
/// </summary>
public sealed class DbInitializer
{
    private readonly IDbConnectionFactory _factory;
    private readonly IPasswordHasher _hasher;
    private const string Schema = @"
        DROP TABLE IF EXISTS answers CASCADE;
        DROP TABLE IF EXISTS test_attempts CASCADE;
        DROP TABLE IF EXISTS questions CASCADE;
        DROP TABLE IF EXISTS tests CASCADE;
        DROP TABLE IF EXISTS students CASCADE;
        DROP TABLE IF EXISTS groups CASCADE;

        CREATE TABLE groups (
            id   SERIAL PRIMARY KEY,
            name TEXT NOT NULL UNIQUE);

        CREATE TABLE students (
            id            SERIAL PRIMARY KEY,
            full_name     TEXT NOT NULL,
            group_id      INT  NOT NULL REFERENCES groups(id),
            login         TEXT NOT NULL UNIQUE,
            password_hash TEXT NOT NULL,
            role          TEXT NOT NULL DEFAULT 'Student');

        CREATE TABLE tests (
            id    SERIAL PRIMARY KEY,
            title TEXT NOT NULL);

        CREATE TABLE questions (
            id             SERIAL PRIMARY KEY,
            test_id        INT  NOT NULL REFERENCES tests(id),
            text           TEXT NOT NULL,
            correct_answer TEXT NOT NULL);

        CREATE TABLE test_attempts (
            id          SERIAL PRIMARY KEY,
            student_id  INT NOT NULL REFERENCES students(id),
            test_id     INT NOT NULL REFERENCES tests(id),
            started_at  TIMESTAMP NOT NULL,
            finished_at TIMESTAMP NULL,
            score       INT NOT NULL DEFAULT 0);

        CREATE TABLE answers (
            id           SERIAL PRIMARY KEY,
            attempt_id   INT NOT NULL REFERENCES test_attempts(id),
            question_id  INT NOT NULL REFERENCES questions(id),
            given_answer TEXT NOT NULL,
            is_correct   BOOLEAN NOT NULL);

        CREATE INDEX ix_attempts_student ON test_attempts(student_id);
        CREATE INDEX ix_attempts_test    ON test_attempts(test_id);
        CREATE INDEX ix_answers_attempt  ON answers(attempt_id);
        CREATE INDEX ix_answers_question ON answers(question_id);";

    public DbInitializer(IDbConnectionFactory factory, IPasswordHasher hasher)
    {
        _factory = factory;
        _hasher = hasher;
    }

    public async Task InitializeAsync()
    {
        using var conn = _factory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(Schema, transaction: tx);

        // --- Группы ---
        var groupIds = new List<int>();
        foreach (var name in new[] { "ИС-21", "ИС-22", "ПО-21" })
        {
            int id = await conn.ExecuteScalarAsync<int>(
                "INSERT INTO groups(name) VALUES (@name) RETURNING id;", new { name }, tx);
            groupIds.Add(id);
        }

        // --- Преподаватель ---
        await conn.ExecuteAsync(
            @"INSERT INTO students(full_name, group_id, login, password_hash, role)
              VALUES (@fn, @gid, @login, @hash, 'Teacher');",
            new { fn = "Преподаватель Иванов И.И.", gid = groupIds[0], login = "teacher", hash = _hasher.Hash("password") }, tx);

        // --- Студенты ---
        string[] names =
        {
            "Алексеев А.А.", "Борисова Б.Б.", "Воронов В.В.", "Григорьева Г.Г.",
            "Дмитриев Д.Д.", "Егорова Е.Е.", "Жуков Ж.Ж.", "Зайцева З.З.",
            "Иванов И.И.", "Кузнецова К.К.", "Лебедев Л.Л.", "Морозова М.М."
        };
        var studentIds = new List<int>();
        for (int i = 0; i < names.Length; i++)
        {
            int id = await conn.ExecuteScalarAsync<int>(
                @"INSERT INTO students(full_name, group_id, login, password_hash, role)
                  VALUES (@fn, @gid, @login, @hash, 'Student') RETURNING id;",
                new { fn = names[i], gid = groupIds[i % groupIds.Count], login = $"student{i + 1}", hash = _hasher.Hash("password") }, tx);
            studentIds.Add(id);
        }

        // --- Тесты и вопросы ---
        var testIds = new List<int>();
        var questionsByTest = new Dictionary<int, List<int>>();
        var tests = new[] { "Основы C#", "Базы данных SQL", "ASP.NET Core" };
        foreach (var title in tests)
        {
            int testId = await conn.ExecuteScalarAsync<int>(
                "INSERT INTO tests(title) VALUES (@title) RETURNING id;", new { title }, tx);
            testIds.Add(testId);
            var qIds = new List<int>();
            for (int q = 1; q <= 5; q++)
            {
                int qId = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO questions(test_id, text, correct_answer)
                      VALUES (@tid, @text, @ans) RETURNING id;",
                    new { tid = testId, text = $"{title}: вопрос {q}", ans = "A" }, tx);
                qIds.Add(qId);
            }
            questionsByTest[testId] = qIds;
        }

        // --- Попытки и ответы (со случайным распределением по времени и баллам) ---
        var rnd = new Random(42);
        foreach (var studentId in studentIds)
        {
            foreach (var testId in testIds)
            {
                int attemptsCount = rnd.Next(1, 3);
                for (int a = 0; a < attemptsCount; a++)
                {
                    var started = DateTime.UtcNow
                        .AddDays(-rnd.Next(1, 40))
                        .AddHours(rnd.Next(8, 23))
                        .AddMinutes(rnd.Next(0, 60));

                    var questions = questionsByTest[testId];
                    int correct = 0;
                    foreach (var _ in questions)
                        if (rnd.NextDouble() < 0.65) correct++;

                    int score = (int)Math.Round(100.0 * correct / questions.Count);
                    var finished = started.AddMinutes(rnd.Next(5, 30));

                    int attemptId = await conn.ExecuteScalarAsync<int>(
                        @"INSERT INTO test_attempts(student_id, test_id, started_at, finished_at, score)
                          VALUES (@sid, @tid, @start, @finish, @score) RETURNING id;",
                        new { sid = studentId, tid = testId, start = started, finish = finished, score }, tx);

                    int placed = 0;
                    foreach (var qId in questions)
                    {
                        bool isCorrect = placed < correct;
                        placed++;
                        await conn.ExecuteAsync(
                            @"INSERT INTO answers(attempt_id, question_id, given_answer, is_correct)
                              VALUES (@aid, @qid, @ans, @ok);",
                            new { aid = attemptId, qid = qId, ans = isCorrect ? "A" : "B", ok = isCorrect }, tx);
                    }
                }
            }
        }

        tx.Commit();
    }
}
