using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Wordle.Interfaces;

public interface IWordleRepository
{
    Task<IReadOnlyList<WordleWord>> GetActiveWordsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WordleWord>> GetAnswerWordsAsync(CancellationToken cancellationToken = default);
}
