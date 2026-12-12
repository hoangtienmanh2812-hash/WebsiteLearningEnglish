using EnglishLearning.Application.Features.Wordle;

namespace EnglishLearning.UnitTests;

public class WordleScoringTests
{
    [Fact]
    public void Evaluate_DoesNotMarkDuplicateLettersBeyondAnswerCount()
    {
        var feedback = WordleScoring.Evaluate("ALLEY", "APPLE");

        Assert.Equal(
            ["correct", "present", "absent", "present", "absent"],
            feedback.Select(item => item.Status));
    }

    [Fact]
    public void Evaluate_UsesExactMatchesBeforeCountingRepeatedLetters()
    {
        var feedback = WordleScoring.Evaluate("EASES", "EERIE");

        Assert.Equal(
            ["correct", "absent", "absent", "present", "absent"],
            feedback.Select(item => item.Status));
    }

    [Fact]
    public void SelectDailyWord_IsStableAndIgnoresInvalidEntries()
    {
        var date = new DateOnly(2026, 12, 12);
        var firstSelection = WordleScoring.SelectDailyWord(
            ["zebra", "apple", "toolong", "bad!"],
            date);
        var secondSelection = WordleScoring.SelectDailyWord(
            ["bad!", "apple", "zebra", "toolong"],
            date);

        Assert.Equal(firstSelection, secondSelection);
        Assert.Contains(firstSelection, new[] { "APPLE", "ZEBRA" });
    }
}
