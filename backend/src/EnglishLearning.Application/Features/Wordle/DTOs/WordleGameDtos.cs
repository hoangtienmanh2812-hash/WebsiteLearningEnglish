namespace EnglishLearning.Application.Features.Wordle.DTOs;

public sealed record WordleLetterFeedback(char Letter, string Status);

public sealed record WordleGuessResult(
    string Guess,
    IReadOnlyList<WordleLetterFeedback> Feedback);

public sealed record WordleWordDetails(
    string Word,
    string Meaning,
    string? Phonetic,
    string? Example);

public sealed record WordleGameResponse(
    Guid GameId,
    string Mode,
    string? DailyDate,
    IReadOnlyList<WordleGuessResult> Guesses,
    int RemainingAttempts,
    string Status,
    WordleWordDetails? Answer);
