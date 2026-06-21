using Moq;
using Uspeh.Api.Models;
using Uspeh.Api.Repositories;
using Uspeh.Api.Services;
using Xunit;

namespace Uspeh.Tests;

public class ReportServiceTests
{
    private readonly Mock<IReportRepository> _repo = new(MockBehavior.Strict);
    private ReportService Service => new(_repo.Object);

    private static CurrentUser Student(int id) => new(id, Roles.Student);
    private static CurrentUser Teacher(int id) => new(id, Roles.Teacher);

    [Fact]
    public async Task GetStudentAttempts_OwnId_ReturnsData()
    {
        var expected = new List<StudentAttemptRow>
        {
            new(1, "C#", DateTime.UtcNow, DateTime.UtcNow, 80, 5, 4)
        };
        _repo.Setup(r => r.GetStudentAttemptsAsync(7))
             .ReturnsAsync(expected);

        var result = await Service.GetStudentAttemptsAsync(7, Student(7));

        Assert.Single(result);
        Assert.Equal(80, result[0].Score);
    }

    [Fact]
    public async Task GetStudentAttempts_OtherStudentId_Throws()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Service.GetStudentAttemptsAsync(99, Student(7)));

        _repo.Verify(r => r.GetStudentAttemptsAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetStudentAttempts_Teacher_AccessesAnyStudent()
    {
        _repo.Setup(r => r.GetStudentAttemptsAsync(99))
             .ReturnsAsync(new List<StudentAttemptRow>());

        var result = await Service.GetStudentAttemptsAsync(99, Teacher(1));

        Assert.Empty(result);
        _repo.Verify(r => r.GetStudentAttemptsAsync(99), Times.Once);
    }

    [Fact]
    public async Task GetStudentVsGroup_OtherStudent_Throws()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Service.GetStudentVsGroupAsync(5, Student(6)));
    }

    [Fact]
    public async Task GetStudentVsGroup_OwnId_Delegates()
    {
        var expected = new StudentVsGroup(3, "Иванов", "ИС-21", 75, 70, 5);
        _repo.Setup(r => r.GetStudentVsGroupAsync(3)).ReturnsAsync(expected);

        var result = await Service.GetStudentVsGroupAsync(3, Student(3));

        Assert.NotNull(result);
        Assert.Equal(5, result!.Difference);
    }

    [Fact]
    public async Task GetStudentAverageScores_DelegatesToRepository()
    {
        var data = new List<StudentAverageScore> { new(1, "A", "ИС-21", 3, 88.5) };
        _repo.Setup(r => r.GetStudentAverageScoresAsync()).ReturnsAsync(data);

        var result = await Service.GetStudentAverageScoresAsync();

        Assert.Equal(88.5, result[0].AverageScore);
        _repo.Verify(r => r.GetStudentAverageScoresAsync(), Times.Once);
    }

    [Theory]
    [InlineData(0, 10)]    // некорректное значение -> по умолчанию 10
    [InlineData(-5, 10)]
    [InlineData(500, 10)]
    [InlineData(15, 15)]   // валидное значение проходит как есть
    public async Task GetHardestQuestions_NormalizesTop(int input, int expectedTop)
    {
        _repo.Setup(r => r.GetHardestQuestionsAsync(expectedTop))
             .ReturnsAsync(new List<HardestQuestion>());

        await Service.GetHardestQuestionsAsync(input);

        _repo.Verify(r => r.GetHardestQuestionsAsync(expectedTop), Times.Once);
    }

    [Fact]
    public void EnsureCanAccess_SameId_DoesNotThrow()
    {
        var ex = Record.Exception(() => ReportService.EnsureCanAccess(42, Student(42)));
        Assert.Null(ex);
    }

    [Fact]
    public void EnsureCanAccess_DifferentId_Throws()
    {
        Assert.Throws<UnauthorizedAccessException>(
            () => ReportService.EnsureCanAccess(42, Student(1)));
    }
}
