using EnglishLearning.Application.Features.Wordle.Interfaces;
using EnglishLearning.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnglishLearning.Infrastructure.Data.Repositories;

public sealed class WordleRepository : IWordleRepository
{
    private readonly ApplicationDbContext _context;

    public WordleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<WordleWord>> GetActiveWordsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.WordleWords
            .AsNoTracking()
            .Where(word => word.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WordleWord>> GetAnswerWordsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.WordleWords
            .AsNoTracking()
            .Where(word => word.IsActive && word.IsAnswer)
            .ToListAsync(cancellationToken);
    }

}
