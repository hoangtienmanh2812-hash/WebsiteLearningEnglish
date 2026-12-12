namespace EnglishLearning.Application.Features.WordBlast.Interfaces;

public interface IWordBlastSessionStore
{
    WordBlastGameSession? Find(Guid gameId);
    void Add(WordBlastGameSession session);
}
