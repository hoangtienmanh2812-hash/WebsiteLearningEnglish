using EnglishLearning.Application.Features.WordBlast;
using EnglishLearning.Application.Features.WordBlast.DTOs;
using EnglishLearning.Application.Features.WordBlast.Interfaces;
using EnglishLearning.Application.Features.WordBlast.Services;
using EnglishLearning.Application.Features.Wordle.Interfaces;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.UnitTests;

public sealed class WordBlastGameServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public async Task StartGame_HidesAnswerAndCreatesFourDistinctOptionsPerQuestion()
    {
        var (service, store, _) = CreateService(CreateWords(12));

        var game = await service.StartGameAsync(UserId);
        var session = Assert.IsType<WordBlastGameSession>(store.Find(game.GameId));

        Assert.Equal("inProgress", game.Status);
        Assert.Null(game.CurrentQuestion?.CorrectWord);
        Assert.Equal(4, game.CurrentQuestion?.Options.Count);
        Assert.Equal(
            4,
            game.CurrentQuestion?.Options.Select(option => option.Word).Distinct().Count());
        Assert.Equal(
            10,
            session.Questions.Select(question => question.Answer.Word).Distinct().Count());
    }

    [Fact]
    public async Task Shoot_RejectsOptionsOutsideQuestionAndAwardsPointsOnlyOnce()
    {
        var (service, store, _) = CreateService(CreateWords(10));
        var game = await service.StartGameAsync(UserId);
        var session = Assert.IsType<WordBlastGameSession>(store.Find(game.GameId));
        var answer = session.Questions[0].Answer.Word;
        var correctOption = Assert.Single(
            game.CurrentQuestion!.Options,
            option => option.Word == answer);

        Assert.Throws<WordBlastInvalidOptionException>(
            () => service.Shoot(UserId, game.GameId, Guid.NewGuid()));

        var response = service.Shoot(UserId, game.GameId, correctOption.OptionId);
        Assert.Equal("correct", response.Outcome);
        Assert.Equal(answer, response.CorrectWord);
        Assert.Equal(10, response.PointsEarned);
        Assert.Equal(10, response.Game.Score);
        Assert.Equal(1, response.Game.CorrectAnswers);
        Assert.Equal(answer, response.Game.CurrentQuestion?.CorrectWord);

        Assert.Throws<WordBlastQuestionAlreadyResolvedException>(
            () => service.Shoot(UserId, game.GameId, correctOption.OptionId));
        Assert.Equal(10, service.GetGame(UserId, game.GameId).Score);
    }

    [Fact]
    public async Task Advance_RecordsTimeoutAndCompletesAfterTenQuestions()
    {
        var (service, _, clock) = CreateService(CreateWords(10));
        var game = await service.StartGameAsync(UserId);

        Assert.Throws<WordBlastQuestionNotExpiredException>(
            () => service.Advance(UserId, game.GameId));

        WordBlastGameResponse? latestGame = null;
        for (var question = 0; question < 10; question++)
        {
            clock.Advance(TimeSpan.FromSeconds(10));
            latestGame = service.Advance(UserId, game.GameId).Game;
        }

        Assert.NotNull(latestGame);
        Assert.Equal("completed", latestGame.Status);
        Assert.Null(latestGame.CurrentQuestion);
        Assert.Equal(0, latestGame.Score);
        Assert.Equal(0, latestGame.CorrectAnswers);
        Assert.Equal(10, latestGame.WrongAnswers);
        Assert.Equal(0, latestGame.Result?.AccuracyPercentage);
    }

    [Fact]
    public async Task StartGame_RequiresAtLeastFourActiveWords()
    {
        var (service, _, _) = CreateService(CreateWords(3));

        await Assert.ThrowsAsync<WordBlastWordsUnavailableException>(
            () => service.StartGameAsync(UserId));
    }

    private static (WordBlastGameService Service, TestSessionStore Store, FixedTimeProvider Clock)
        CreateService(IReadOnlyList<WordleWord> words)
    {
        var repository = new TestWordleRepository(words);
        var store = new TestSessionStore();
        var clock = new FixedTimeProvider(
            new DateTimeOffset(2026, 12, 12, 0, 0, 0, TimeSpan.Zero));
        return (new WordBlastGameService(repository, store, clock), store, clock);
    }

    private static IReadOnlyList<WordleWord> CreateWords(int count) =>
        new[]
        {
            "APPLE", "BREAD", "CHAIR", "DREAM", "EARTH",
            "FLAME", "GRAPE", "HOUSE", "IMAGE", "JUICE",
            "KNIFE", "LEMON"
        }
        .Take(count)
        .Select((word, index) => new WordleWord
        {
            Id = index + 1,
            Word = word,
            Meaning = $"Nghĩa {word}",
            IsActive = true
        })
        .ToArray();

    private sealed class TestWordleRepository : IWordleRepository
    {
        private readonly IReadOnlyList<WordleWord> _words;

        public TestWordleRepository(IReadOnlyList<WordleWord> words)
        {
            _words = words;
        }

        public Task<IReadOnlyList<WordleWord>> GetActiveWordsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_words);

        public Task<IReadOnlyList<WordleWord>> GetAnswerWordsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WordleWord>>(
                _words.Where(item => item.IsActive && item.IsAnswer).ToArray());
    }

    private sealed class TestSessionStore : IWordBlastSessionStore
    {
        private readonly Dictionary<Guid, WordBlastGameSession> _sessions = [];

        public WordBlastGameSession? Find(Guid gameId) =>
            _sessions.TryGetValue(gameId, out var session) ? session : null;

        public void Add(WordBlastGameSession session) => _sessions[session.Id] = session;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now += duration;
    }
}
