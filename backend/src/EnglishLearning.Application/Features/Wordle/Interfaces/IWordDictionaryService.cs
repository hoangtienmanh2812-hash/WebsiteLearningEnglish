namespace EnglishLearning.Application.Features.Wordle.Interfaces;

public interface IWordDictionaryService
{
    Task<bool> IsValidWordAsync(string word, CancellationToken cancellationToken = default);
}
