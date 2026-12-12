using EnglishLearning.Application.Features.Wordle;
using EnglishLearning.Application.Features.Wordle.Interfaces;
using EnglishLearning.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace EnglishLearning.Infrastructure.Data;

public sealed class WordleGameSessionStore : IWordleGameSessionStore
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(2);
    private readonly IMemoryCache _cache;
    private readonly object _syncRoot = new();

    public WordleGameSessionStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public WordleGameSession? Find(Guid gameId)
    {
        return _cache.TryGetValue(GameKey(gameId), out WordleGameSession? session)
            ? session
            : null;
    }

    public WordleGameSession? FindDaily(Guid userId, DateOnly date)
    {
        lock (_syncRoot)
        {
            if (!_cache.TryGetValue(DailyKey(userId, date), out Guid gameId))
            {
                return null;
            }

            return Find(gameId);
        }
    }

    public WordleGameSession GetOrAddDaily(
        Guid userId,
        DateOnly date,
        WordleGameSession candidate)
    {
        lock (_syncRoot)
        {
            var dailyKey = DailyKey(userId, date);
            if (_cache.TryGetValue(dailyKey, out Guid existingGameId) &&
                Find(existingGameId) is { } existingSession)
            {
                return existingSession;
            }

            _cache.Set(GameKey(candidate.Id), candidate, SessionLifetime);
            _cache.Set(dailyKey, candidate.Id, SessionLifetime);
            return candidate;
        }
    }

    public WordleWord? FindDailyWord(DateOnly date)
    {
        lock (_syncRoot)
        {
            return _cache.TryGetValue(DailyWordKey(date), out WordleWord? word)
                ? word
                : null;
        }
    }

    public WordleWord GetOrAddDailyWord(DateOnly date, WordleWord candidate)
    {
        lock (_syncRoot)
        {
            var key = DailyWordKey(date);
            if (_cache.TryGetValue(key, out WordleWord? existingWord) &&
                existingWord is not null)
            {
                return existingWord;
            }

            _cache.Set(key, candidate, SessionLifetime);
            return candidate;
        }
    }

    public void AddPractice(WordleGameSession session)
    {
        _cache.Set(GameKey(session.Id), session, SessionLifetime);
    }

    private static string GameKey(Guid gameId) => $"wordle:game:{gameId:N}";

    private static string DailyKey(Guid userId, DateOnly date) =>
        $"wordle:daily:{userId:N}:{date:yyyyMMdd}";

    private static string DailyWordKey(DateOnly date) =>
        $"wordle:daily-answer:{date:yyyyMMdd}";
}
