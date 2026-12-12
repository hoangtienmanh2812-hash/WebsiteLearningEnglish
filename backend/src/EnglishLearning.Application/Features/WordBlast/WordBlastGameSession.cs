using EnglishLearning.Application.Features.WordBlast.DTOs;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.WordBlast;

public enum WordBlastGameStatus
{
    InProgress,
    Completed
}

public sealed class WordBlastQuestionState
{
    public WordleWord Answer { get; init; } = new();
    public IReadOnlyList<WordBlastOption> Options { get; init; } = [];
    public string? Outcome { get; set; }
    public Guid? SelectedOptionId { get; set; }
}

public sealed class WordBlastGameSession
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public List<WordBlastQuestionState> Questions { get; init; } = [];
    public int CurrentQuestionIndex { get; set; }
    public DateTimeOffset DeadlineUtc { get; set; }
    public int Score { get; set; }
    public int CorrectAnswers { get; set; }
    public int WrongAnswers { get; set; }
    public WordBlastGameStatus Status { get; set; }
    public object SyncRoot { get; } = new();
}
