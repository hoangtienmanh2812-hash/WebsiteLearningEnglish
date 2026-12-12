using EnglishLearning.Application.Features.Wordle.DTOs;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Wordle;

public enum WordleGameStatus
{
    InProgress,
    Won,
    Lost
}

public sealed class WordleGameSession
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string Mode { get; init; } = string.Empty;
    public DateOnly? DailyDate { get; init; }
    public WordleWord SecretWord { get; init; } = new();
    public List<WordleGuessResult> Guesses { get; } = [];
    public WordleGameStatus Status { get; set; }
    public object SyncRoot { get; } = new();
    public SemaphoreSlim SubmissionGate { get; } = new(1, 1);
}
