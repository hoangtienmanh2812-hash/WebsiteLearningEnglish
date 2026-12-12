using EnglishLearning.Application.Features.Progress;

namespace EnglishLearning.UnitTests;

public class LessonPassCriteriaTests
{
    [Theory]
    [InlineData(5, 10, false)]
    [InlineData(6, 10, true)]
    [InlineData(4, 8, false)]
    [InlineData(5, 8, true)]
    [InlineData(2, 5, false)]
    [InlineData(3, 5, true)]
    [InlineData(0, 0, false)]
    [InlineData(-1, 5, false)]
    [InlineData(6, 5, false)]
    public void HasPassed_AppliesStrictMajorityRule(
        int correctAnswers,
        int totalQuestions,
        bool expected)
    {
        Assert.Equal(expected, LessonPassCriteria.HasPassed(correctAnswers, totalQuestions));
    }
}
