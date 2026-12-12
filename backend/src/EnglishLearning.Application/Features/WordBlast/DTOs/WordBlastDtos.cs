namespace EnglishLearning.Application.Features.WordBlast.DTOs;

public sealed record WordBlastOption(Guid OptionId, string Word);

public sealed record WordBlastQuestion(
    int Number,
    int TotalQuestions,
    string Meaning,
    DateTimeOffset DeadlineUtc,
    IReadOnlyList<WordBlastOption> Options,
    string? Outcome,
    Guid? SelectedOptionId,
    string? CorrectWord);

public sealed record WordBlastResult(
    int TotalQuestions,
    int Score,
    int CorrectAnswers,
    int WrongAnswers,
    int AccuracyPercentage);

public sealed record WordBlastGameResponse(
    Guid GameId,
    string Status,
    int Score,
    int CorrectAnswers,
    int WrongAnswers,
    WordBlastQuestion? CurrentQuestion,
    WordBlastResult? Result);

public sealed record WordBlastShotResponse(
    string Outcome,
    string CorrectWord,
    int PointsEarned,
    WordBlastGameResponse Game);

public sealed record WordBlastAdvanceResponse(
    string? PreviousOutcome,
    string? CorrectWord,
    WordBlastGameResponse Game);

public sealed record WordBlastShotRequest(Guid OptionId);
