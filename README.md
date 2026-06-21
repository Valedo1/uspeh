# Успех — система анализа успеваемости студентов

Веб-API на **ASP.NET Core 8** + **PostgreSQL**, формирующее отчёты о прохождении
тестов студентами. Доступ к данным — через **Dapper**. Поддержаны два механизма
авторизации (**JWT** и **Cookie**), есть проект unit-тестов и CI на GitHub Actions.

## Возможности

- **8 отчётов** (Dapper / чистый SQL).
- **JWT-авторизация**: эндпоинт входа выдаёт токен; студент видит персональные
  отчёты только по своему `StudentId`.
- **Cookie-авторизация**: эндпоинт входа кладёт сессионный ключ в cookie; то же
  правило доступа.
- **Unit-тесты** (xUnit + Moq), > 8 тестов.
- **CI** (GitHub Actions): сборка + запуск тестов на каждый push.
- **Доп. задание**: (1) рефакторинг — выделены классы `JwtAuthService` и
  `CookieAuthService`; (2) дополнительные отчёты (топ сложных вопросов,
  сравнение со средним по группе, активность по часам суток).

## Архитектура

```
src/Uspeh.Api
├── Controllers      AuthController, ReportsController
├── Services         IReportService / ReportService  (бизнес-логика + проверка доступа)
├── Repositories     IReportRepository / ReportRepository  (SQL через Dapper)
├── Auth             JwtAuthService, CookieAuthService, PasswordHasher, UserRepository
├── Data             IDbConnectionFactory, NpgsqlConnectionFactory, DbInitializer
└── Models           DTO отчётов и авторизации
tests/Uspeh.Tests    ReportServiceTests, JwtAuthServiceTests, PasswordHasherTests
.github/workflows    ci.yml
db/schema.sql        схема БД
```

## Быстрый старт

```bash
# 1. Поднять PostgreSQL
docker compose up -d

# 2. Запустить API (при старте БД авто-инициализируется демо-данными)
dotnet run --project src/Uspeh.Api

# 3. Открыть Swagger
#    http://localhost:5000/swagger  (или порт из консоли)
```

Авто-инициализация управляется флагом `Database:AutoInit` в `appsettings.json`.

### Демо-учётные записи (пароль у всех — `password`)

| Логин      | Роль     | Доступ                                  |
|------------|----------|------------------------------------------|
| `teacher`  | Teacher  | все отчёты, любой StudentId               |
| `student1` | Student  | только свои персональные отчёты           |
| `student2…student12` | Student | только свои персональные отчёты |

## Авторизация

### JWT
```bash
# Логин -> получить токен
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"login":"student1","password":"password"}'

# Запрос отчёта с токеном
curl http://localhost:5000/api/reports/me/attempts \
  -H "Authorization: Bearer <ТОКЕН>"
```

### Cookie
```bash
curl -c cookies.txt -X POST http://localhost:5000/api/auth/login-cookie \
  -H "Content-Type: application/json" \
  -d '{"login":"student1","password":"password"}'

curl -b cookies.txt http://localhost:5000/api/reports/me/attempts
```

Попытка студента запросить чужой `StudentId` → **403 Forbidden**.

## Эндпоинты отчётов

| Метод/маршрут | Отчёт | Доступ |
|---|---|---|
| `GET /api/reports/students/average` | Средний балл по студентам | Teacher |
| `GET /api/reports/groups/average` | Средний балл по группам | Teacher |
| `GET /api/reports/questions/hardest?top=10` | Топ вопросов с худшим % верных ответов | Teacher |
| `GET /api/reports/activity/hourly` | Активность по часам суток | Teacher |
| `GET /api/reports/tests/pass-rate?passScore=60` | % успешных прохождений тестов | Teacher |
| `GET /api/reports/leaderboard?top=10` | Рейтинг студентов | любой |
| `GET /api/reports/students/{id}/attempts` | История прохождений студента | свой id / Teacher |
| `GET /api/reports/students/{id}/vs-group` | Сравнение со средним по группе | свой id / Teacher |
| `GET /api/reports/me/attempts` | Мои прохождения | любой |

## Тесты

```bash
dotnet test
```

## CI

`.github/workflows/ci.yml` на каждый push/PR: `restore → build (Release) → test`.
