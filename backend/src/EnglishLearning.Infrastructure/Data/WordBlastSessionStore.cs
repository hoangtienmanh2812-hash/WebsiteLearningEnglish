using EnglishLearning.Application.Features.WordBlast;
using EnglishLearning.Application.Features.WordBlast.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace EnglishLearning.Infrastructure.Data;

public sealed class WordBlastSessionStore : IWordBlastSessionStore
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(2);
    private readonly IMemoryCache _cache;

    public WordBlastSessionStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public WordBlastGameSession? Find(Guid gameId)
    {
        return _cache.TryGetValue(SessionKey(gameId), out WordBlastGameSession? session)
            ? session
            : null;
    }

    public void Add(WordBlastGameSession session)
    {
        _cache.Set(SessionKey(session.Id), session, SessionLifetime);
    }

    private static string SessionKey(Guid gameId) => $"wordblast:game:{gameId:N}";
}
