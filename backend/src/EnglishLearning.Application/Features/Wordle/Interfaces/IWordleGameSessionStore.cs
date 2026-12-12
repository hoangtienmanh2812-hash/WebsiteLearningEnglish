using EnglishLearning.Application.Features.Wordle;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Wordle.Interfaces;

public interface IWordleGameSessionStore
{
    WordleGameSession? Find(Guid gameId);
    WordleGameSession? FindDaily(Guid userId, DateOnly date);
    WordleGameSession GetOrAddDaily(Guid userId, DateOnly date, WordleGameSession candidate);
    WordleWord? FindDailyWord(DateOnly date);
    WordleWord GetOrAddDailyWord(DateOnly date, WordleWord candidate);
    void AddPractice(WordleGameSession session);
}
