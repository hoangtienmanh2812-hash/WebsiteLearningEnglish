using EnglishLearning.Application.Features.Wordle;
using EnglishLearning.Application.Features.Wordle.DTOs;
using EnglishLearning.Application.Features.Wordle.Interfaces;
using EnglishLearning.Application.Features.Wordle.Services;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.UnitTests;

public class WordleGameServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public async Task SubmitGuess_KeepsAnswerPrivateAndEndsAfterSixValidGuesses()
    {
        var (service, store) = CreateService();
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        var firstResponse = await service.SubmitGuessAsync(UserId, game.Id, "ALLEY");

        Assert.Equal("inProgress", firstResponse.Status);
        Assert.Equal(5, firstResponse.RemainingAttempts);
        Assert.Null(firstResponse.Answer);
        Assert.Equal(
            ["correct", "present", "absent", "present", "absent"],
            firstResponse.Guesses[0].Feedback.Select(item => item.Status));

        WordleGameResponse? finalResponse = null;
        for (var attempt = 1; attempt < 6; attempt++)
        {
            finalResponse = await service.SubmitGuessAsync(UserId, game.Id, "CRANE");
        }

        Assert.NotNull(finalResponse);
        Assert.Equal("lost", finalResponse.Status);
        Assert.Equal(0, finalResponse.RemainingAttempts);
        Assert.Equal(6, finalResponse.Guesses.Count);
        Assert.Equal("APPLE", finalResponse.Answer?.Word);
        Assert.Equal("quả táo", finalResponse.Answer?.Meaning);
    }

    [Fact]
    public async Task SubmitGuess_RejectsUnknownWordsWithoutUsingAnAttempt()
    {
        var (service, store) = CreateService();
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        await Assert.ThrowsAsync<WordleGuessRejectedException>(
            () => service.SubmitGuessAsync(UserId, game.Id, "XXXXX"));

        var response = service.GetGame(UserId, game.Id);
        Assert.Empty(response.Guesses);
        Assert.Equal(6, response.RemainingAttempts);
        Assert.Null(response.Answer);
    }

    [Theory]
    [InlineData("TREE")]
    [InlineData("TOOLONG")]
    [InlineData("AB12C")]
    public async Task SubmitGuess_RejectsMalformedWordsWithoutUsingAnAttempt(string guess)
    {
        var (service, store) = CreateService();
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        await Assert.ThrowsAsync<WordleGuessRejectedException>(
            () => service.SubmitGuessAsync(UserId, game.Id, guess));

        var response = service.GetGame(UserId, game.Id);
        Assert.Empty(response.Guesses);
        Assert.Equal(6, response.RemainingAttempts);
    }

    [Fact]
    public async Task SubmitGuess_RevealsVocabularyWhenPlayerWins()
    {
        var (service, store) = CreateService();
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        var response = await service.SubmitGuessAsync(UserId, game.Id, "apple");

        Assert.Equal("won", response.Status);
        Assert.Equal(5, response.RemainingAttempts);
        Assert.Equal("APPLE", response.Answer?.Word);
        Assert.Equal("ˈæp.əl", response.Answer?.Phonetic);
    }

    [Fact]
    public async Task GetDailyGame_UsesTheSameSecretForDifferentPlayers()
    {
        var (service, store) = CreateService();
        var firstResponse = await service.GetDailyGameAsync(UserId);
        var secondUserId = Guid.NewGuid();
        var secondResponse = await service.GetDailyGameAsync(secondUserId);
        var firstSession = store.Find(firstResponse.GameId);
        var secondSession = store.Find(secondResponse.GameId);

        Assert.NotNull(firstSession);
        Assert.NotNull(secondSession);
        Assert.Equal(firstSession.SecretWord.Word, secondSession.SecretWord.Word);
        Assert.True(firstSession.SecretWord.IsAnswer);
        Assert.True(secondSession.SecretWord.IsAnswer);
        Assert.Null(firstResponse.Answer);
        Assert.Null(secondResponse.Answer);
    }

    [Fact]
    public async Task StartPractice_ChoosesOnlyAnswerEligibleWords()
    {
        var (service, store) = CreateService();

        var response = await service.StartPracticeAsync(UserId);

        var session = store.Find(response.GameId);
        Assert.NotNull(session);
        Assert.True(session.SecretWord.IsAnswer);
    }

    [Theory]
    [InlineData("SMALL")]
    [InlineData("EIGHT")]
    public async Task SubmitGuess_AcceptsActiveWordsThatAreNotAnswerEligible(string guess)
    {
        var (service, store) = CreateService();
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        var response = await service.SubmitGuessAsync(UserId, game.Id, guess);

        Assert.Single(response.Guesses);
        Assert.Equal(5, response.RemainingAttempts);
        Assert.Null(response.Answer);
    }

    [Fact]
    public async Task SubmitGuess_AcceptsDictionaryWordMissingFromDatabase()
    {
        var (service, store) = CreateService();
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        var response = await service.SubmitGuessAsync(UserId, game.Id, "EIGHT");

        Assert.Single(response.Guesses);
        Assert.Equal("EIGHT", response.Guesses[0].Guess);
        Assert.Equal(5, response.RemainingAttempts);
    }

    [Fact]
    public async Task SubmitGuess_DoesNotConsumeAttemptWhenDictionaryIsUnavailable()
    {
        var (service, store) = CreateService(new UnavailableWordDictionary());
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        await Assert.ThrowsAsync<WordDictionaryUnavailableException>(
            () => service.SubmitGuessAsync(UserId, game.Id, "SMALL"));

        var response = service.GetGame(UserId, game.Id);
        Assert.Empty(response.Guesses);
        Assert.Equal(6, response.RemainingAttempts);
    }

    [Fact]
    public async Task SubmitGuess_RejectsConcurrentSubmissionWithoutConsumingAnotherAttempt()
    {
        var dictionary = new BlockingWordDictionary();
        var (service, store) = CreateService(dictionary);
        var game = CreateGame("APPLE");
        store.AddPractice(game);

        var firstSubmission = service.SubmitGuessAsync(UserId, game.Id, "SMALL");
        await dictionary.WaitUntilStartedAsync();

        await Assert.ThrowsAsync<WordleSubmissionInProgressException>(
            () => service.SubmitGuessAsync(UserId, game.Id, "EIGHT"));

        dictionary.Complete();
        var response = await firstSubmission;
        Assert.Single(response.Guesses);
        Assert.Equal(5, response.RemainingAttempts);
    }

    private static (WordleGameService Service, TestSessionStore Store) CreateService(
        IWordDictionaryService? wordDictionary = null)
    {
        var words = new[]
        {
            new WordleWord { Word = "APPLE", Meaning = "quả táo", Phonetic = "ˈæp.əl", IsActive = true },
            new WordleWord { Word = "ALLEY", Meaning = "ngõ nhỏ", IsActive = true },
            new WordleWord { Word = "CRANE", Meaning = "con sếu", IsActive = true },
            new WordleWord { Word = "SMALL", Meaning = "nhỏ", IsActive = true, IsAnswer = false },
            new WordleWord { Word = "EIGHT", Meaning = "số tám; tám", IsActive = true, IsAnswer = false }
        };
        var repository = new TestWordleRepository(words);
        var store = new TestSessionStore();
        wordDictionary ??= new TestWordDictionary(["APPLE", "ALLEY", "CRANE", "SMALL", "EIGHT"]);
        var service = new WordleGameService(
            repository,
            wordDictionary,
            store,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero)));

        return (service, store);
    }

    private static WordleGameSession CreateGame(string word)
    {
        return new WordleGameSession
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            Mode = "practice",
            SecretWord = new WordleWord
            {
                Word = word,
                Meaning = "quả táo",
                Phonetic = "ˈæp.əl",
                Example = "I ate an apple."
            },
            Status = WordleGameStatus.InProgress
        };
    }

    private sealed class TestWordleRepository : IWordleRepository
    {
        private readonly IReadOnlyList<WordleWord> _words;

        public TestWordleRepository(IReadOnlyList<WordleWord> words)
        {
            _words = words;
        }

        public Task<IReadOnlyList<WordleWord>> GetActiveWordsAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<WordleWord>>(
                _words.Where(item => item.IsActive).ToArray());
        }

        public Task<IReadOnlyList<WordleWord>> GetAnswerWordsAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<WordleWord>>(
                _words.Where(item => item.IsActive && item.IsAnswer).ToArray());
        }
    }

    private sealed class TestWordDictionary : IWordDictionaryService
    {
        private readonly HashSet<string> _validWords;

        public TestWordDictionary(IEnumerable<string> validWords)
        {
            _validWords = new HashSet<string>(validWords, StringComparer.OrdinalIgnoreCase);
        }

        public Task<bool> IsValidWordAsync(string word, CancellationToken cancellationToken = default) =>
            Task.FromResult(_validWords.Contains(word));
    }

    private sealed class UnavailableWordDictionary : IWordDictionaryService
    {
        public Task<bool> IsValidWordAsync(string word, CancellationToken cancellationToken = default) =>
            Task.FromException<bool>(
                new WordDictionaryUnavailableException("Dịch vụ từ điển tạm thời không khả dụng."));
    }

    private sealed class BlockingWordDictionary : IWordDictionaryService
    {
        private readonly TaskCompletionSource _started =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<bool> IsValidWordAsync(string word, CancellationToken cancellationToken = default)
        {
            _started.TrySetResult();
            return _completion.Task.WaitAsync(cancellationToken);
        }

        public Task WaitUntilStartedAsync() => _started.Task;
        public void Complete() => _completion.TrySetResult(true);
    }

    private sealed class TestSessionStore : IWordleGameSessionStore
    {
        private readonly Dictionary<Guid, WordleGameSession> _games = [];
        private readonly Dictionary<(Guid UserId, DateOnly Date), Guid> _dailyGames = [];
        private readonly Dictionary<DateOnly, WordleWord> _dailyWords = [];

        public WordleGameSession? Find(Guid gameId) =>
            _games.TryGetValue(gameId, out var session) ? session : null;

        public WordleGameSession? FindDaily(Guid userId, DateOnly date) =>
            _dailyGames.TryGetValue((userId, date), out var gameId) ? Find(gameId) : null;

        public WordleGameSession GetOrAddDaily(Guid userId, DateOnly date, WordleGameSession candidate)
        {
            var key = (userId, date);
            if (_dailyGames.TryGetValue(key, out var gameId) && Find(gameId) is { } existing)
            {
                return existing;
            }

            _games[candidate.Id] = candidate;
            _dailyGames[key] = candidate.Id;
            return candidate;
        }

        public WordleWord? FindDailyWord(DateOnly date) =>
            _dailyWords.TryGetValue(date, out var word) ? word : null;

        public WordleWord GetOrAddDailyWord(DateOnly date, WordleWord candidate)
        {
            if (!_dailyWords.TryGetValue(date, out var word))
            {
                _dailyWords[date] = candidate;
                return candidate;
            }

            return word;
        }

        public void AddPractice(WordleGameSession session)
        {
            _games[session.Id] = session;
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
