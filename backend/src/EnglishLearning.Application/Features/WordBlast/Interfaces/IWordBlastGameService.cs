using EnglishLearning.Application.Features.WordBlast.DTOs;

namespace EnglishLearning.Application.Features.WordBlast.Interfaces;

public interface IWordBlastGameService
{
    Task<WordBlastGameResponse> StartGameAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    WordBlastGameResponse GetGame(Guid userId, Guid gameId);

    WordBlastShotResponse Shoot(
        Guid userId,
        Guid gameId,
        Guid optionId);

    WordBlastAdvanceResponse Advance(Guid userId, Guid gameId);
}
