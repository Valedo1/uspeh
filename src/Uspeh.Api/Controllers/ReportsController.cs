using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uspeh.Api.Auth;
using Uspeh.Api.Models;
using Uspeh.Api.Services;

namespace Uspeh.Api.Controllers;

/// <summary>
/// Отчёты системы "Успех". Доступ возможен и по JWT, и по Cookie
/// (оба механизма указаны в AuthenticationSchemes).
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize(AuthenticationSchemes =
    JwtBearerDefaults.AuthenticationScheme + "," + CookieAuthenticationDefaults.AuthenticationScheme)]
public sealed class ReportsController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports) => _reports = reports;

    // ---------- Общие отчёты (только преподаватель) ----------

    [HttpGet("students/average")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<IActionResult> StudentsAverage()
        => Ok(await _reports.GetStudentAverageScoresAsync());

    [HttpGet("groups/average")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<IActionResult> GroupsAverage()
        => Ok(await _reports.GetGroupAverageScoresAsync());

    [HttpGet("questions/hardest")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<IActionResult> HardestQuestions([FromQuery] int top = 10)
        => Ok(await _reports.GetHardestQuestionsAsync(top));

    [HttpGet("activity/hourly")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<IActionResult> HourlyActivity()
        => Ok(await _reports.GetHourlyActivityAsync());

    [HttpGet("tests/pass-rate")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<IActionResult> TestPassRate([FromQuery] int passScore = 60)
        => Ok(await _reports.GetTestPassRatesAsync(passScore));

    [HttpGet("leaderboard")]
    public async Task<IActionResult> Leaderboard([FromQuery] int top = 10)
        => Ok(await _reports.GetLeaderboardAsync(top));

    // ---------- Персональные отчёты (свой StudentId / преподаватель) ----------

    [HttpGet("students/{studentId:int}/attempts")]
    public async Task<IActionResult> StudentAttempts(int studentId)
    {
        try
        {
            var result = await _reports.GetStudentAttemptsAsync(studentId, User.ToCurrentUser());
            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("students/{studentId:int}/vs-group")]
    public async Task<IActionResult> StudentVsGroup(int studentId)
    {
        try
        {
            var result = await _reports.GetStudentVsGroupAsync(studentId, User.ToCurrentUser());
            return result is null ? NotFound() : Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>Удобный ярлык: персональные попытки текущего пользователя.</summary>
    [HttpGet("me/attempts")]
    public async Task<IActionResult> MyAttempts()
    {
        var me = User.ToCurrentUser();
        return Ok(await _reports.GetStudentAttemptsAsync(me.StudentId, me));
    }
}
