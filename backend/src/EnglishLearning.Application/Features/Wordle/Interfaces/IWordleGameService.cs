using EnglishLearning.Application.Features.Wordle.DTOs;

namespace EnglishLearning.Application.Features.Wordle.Interfaces;

public interface IWordleGameService
{
    Task<WordleGameResponse> GetDailyGameAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<WordleGameResponse> StartPracticeAsync(Guid userId, CancellationToken cancellationToken = default);
    WordleGameResponse GetGame(Guid userId, Guid gameId);
    Task<WordleGameResponse> SubmitGuessAsync(
        Guid userId,
        Guid gameId,
        string? guess,
        CancellationToken cancellationToken = default);
}
