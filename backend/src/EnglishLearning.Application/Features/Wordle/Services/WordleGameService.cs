using System.Security.Cryptography;
using EnglishLearning.Application.Features.Wordle.DTOs;
using EnglishLearning.Application.Features.Wordle.Interfaces;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.Wordle.Services;

public sealed class WordleGameService : IWordleGameService
{
    private const int MaximumAttempts = 6;
    private readonly IWordleRepository _repository;
    private readonly IWordDictionaryService _wordDictionaryService;
    private readonly IWordleGameSessionStore _sessionStore;
    private readonly TimeProvider _timeProvider;

    public WordleGameService(
        IWordleRepository repository,
        IWordDictionaryService wordDictionaryService,
        IWordleGameSessionStore sessionStore,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _wordDictionaryService = wordDictionaryService;
        _sessionStore = sessionStore;
        _timeProvider = timeProvider;
    }

    public async Task<WordleGameResponse> GetDailyGameAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var existing = _sessionStore.FindDaily(userId, today);
        if (existing is not null)
        {
            lock (existing.SyncRoot)
            {
                return ToResponse(existing);
            }
        }

        var secret = _sessionStore.FindDailyWord(today);
        if (secret is null)
        {
            var words = await GetUsableWordsAsync(cancellationToken);
            var dailyWord = WordleScoring.SelectDailyWord(words.Select(word => word.Word), today);
            var selectedWord = words.First(word =>
                string.Equals(word.Word, dailyWord, StringComparison.OrdinalIgnoreCase));
            secret = _sessionStore.GetOrAddDailyWord(today, selectedWord);
        }

        var candidate = CreateSession(userId, "daily", today, secret);
        var session = _sessionStore.GetOrAddDaily(userId, today, candidate);
        lock (session.SyncRoot)
        {
            return ToResponse(session);
        }
    }

    public async Task<WordleGameResponse> StartPracticeAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var words = await GetUsableWordsAsync(cancellationToken);
        var secret = words[RandomNumberGenerator.GetInt32(words.Count)];
        var session = CreateSession(userId, "practice", null, secret);
        _sessionStore.AddPractice(session);
        lock (session.SyncRoot)
        {
            return ToResponse(session);
        }
    }

    public WordleGameResponse GetGame(Guid userId, Guid gameId)
    {
        var session = GetOwnedSession(userId, gameId);
        lock (session.SyncRoot)
        {
            return ToResponse(session);
        }
    }

    public async Task<WordleGameResponse> SubmitGuessAsync(
        Guid userId,
        Guid gameId,
        string? guess,
        CancellationToken cancellationToken = default)
    {
        var session = GetOwnedSession(userId, gameId);
        if (!await session.SubmissionGate.WaitAsync(0, cancellationToken))
        {
            throw new WordleSubmissionInProgressException();
        }

        try
        {
            lock (session.SyncRoot)
            {
                if (session.Status != WordleGameStatus.InProgress)
                {
                    throw new WordleGameFinishedException();
                }
            }

            if (string.IsNullOrWhiteSpace(guess))
            {
                throw new WordleGuessRejectedException("Hãy nhập một từ gồm đúng 5 chữ cái.");
            }

            var normalizedGuess = WordleScoring.Normalize(guess);
            if (!WordleScoring.IsValidWord(normalizedGuess))
            {
                throw new WordleGuessRejectedException("Từ đoán phải gồm đúng 5 chữ cái tiếng Anh.");
            }

            if (!await _wordDictionaryService.IsValidWordAsync(normalizedGuess, cancellationToken))
            {
                throw new WordleGuessRejectedException("Từ này không hợp lệ hoặc không có trong từ điển tiếng Anh.");
            }

            lock (session.SyncRoot)
            {
                if (session.Status != WordleGameStatus.InProgress)
                {
                    throw new WordleGameFinishedException();
                }

                var answer = WordleScoring.Normalize(session.SecretWord.Word);
                var feedback = WordleScoring.Evaluate(normalizedGuess, answer);
                session.Guesses.Add(new WordleGuessResult(normalizedGuess, feedback));

                if (string.Equals(normalizedGuess, answer, StringComparison.Ordinal))
                {
                    session.Status = WordleGameStatus.Won;
                }
                else if (session.Guesses.Count == MaximumAttempts)
                {
                    session.Status = WordleGameStatus.Lost;
                }

                return ToResponse(session);
            }
        }
        finally
        {
            session.SubmissionGate.Release();
        }
    }

    private async Task<IReadOnlyList<WordleWord>> GetUsableWordsAsync(CancellationToken cancellationToken)
    {
        var words = await _repository.GetAnswerWordsAsync(cancellationToken);
        var usableWords = words
            .Where(word => word.IsAnswer && WordleScoring.IsValidWord(word.Word))
            .GroupBy(word => WordleScoring.Normalize(word.Word), StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(word => WordleScoring.Normalize(word.Word), StringComparer.Ordinal)
            .ToArray();

        return usableWords.Length > 0
            ? usableWords
            : throw new WordleWordsUnavailableException();
    }

    private WordleGameSession GetOwnedSession(Guid userId, Guid gameId)
    {
        var session = _sessionStore.Find(gameId);
        if (session is null || session.UserId != userId)
        {
            throw new WordleGameNotFoundException();
        }

        return session;
    }

    private static WordleGameSession CreateSession(
        Guid userId,
        string mode,
        DateOnly? dailyDate,
        WordleWord secret)
    {
        return new WordleGameSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Mode = mode,
            DailyDate = dailyDate,
            SecretWord = secret,
            Status = WordleGameStatus.InProgress
        };
    }

    private static WordleGameResponse ToResponse(WordleGameSession session)
    {
        var isFinished = session.Status != WordleGameStatus.InProgress;
        var answer = isFinished
            ? new WordleWordDetails(
                WordleScoring.Normalize(session.SecretWord.Word),
                session.SecretWord.Meaning,
                session.SecretWord.Phonetic,
                session.SecretWord.Example)
            : null;

        return new WordleGameResponse(
            session.Id,
            session.Mode,
            session.DailyDate?.ToString("yyyy-MM-dd"),
            session.Guesses.ToArray(),
            MaximumAttempts - session.Guesses.Count,
            session.Status switch
            {
                WordleGameStatus.InProgress => "inProgress",
                WordleGameStatus.Won => "won",
                WordleGameStatus.Lost => "lost",
                _ => throw new InvalidOperationException("Trạng thái Wordle không hợp lệ.")
            },
            answer);
    }
}
