using System.Security.Cryptography;
using EnglishLearning.Application.Features.WordBlast.DTOs;
using EnglishLearning.Application.Features.WordBlast.Interfaces;
using EnglishLearning.Application.Features.Wordle.Interfaces;
using EnglishLearning.Application.Features.Wordle;
using EnglishLearning.Domain.Entities;

namespace EnglishLearning.Application.Features.WordBlast.Services;

public sealed class WordBlastGameService : IWordBlastGameService
{
    private const int TotalQuestions = 10;
    private const int OptionsPerQuestion = 4;
    private const int PointsPerCorrectAnswer = 10;
    private static readonly TimeSpan QuestionDuration = TimeSpan.FromSeconds(10);
    private readonly IWordleRepository _wordRepository;
    private readonly IWordBlastSessionStore _sessionStore;
    private readonly TimeProvider _timeProvider;

    public WordBlastGameService(
        IWordleRepository wordRepository,
        IWordBlastSessionStore sessionStore,
        TimeProvider timeProvider)
    {
        _wordRepository = wordRepository;
        _sessionStore = sessionStore;
        _timeProvider = timeProvider;
    }

    public async Task<WordBlastGameResponse> StartGameAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var words = await GetUsableWordsAsync(cancellationToken);
        var answerWords = SelectAnswerWords(words);
        var questions = answerWords
            .Select(answer => CreateQuestion(answer, words))
            .ToList();
        var session = new WordBlastGameSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Questions = questions,
            DeadlineUtc = _timeProvider.GetUtcNow().Add(QuestionDuration),
            Status = WordBlastGameStatus.InProgress
        };

        _sessionStore.Add(session);
        return ToResponse(session);
    }

    public WordBlastGameResponse GetGame(Guid userId, Guid gameId)
    {
        var session = GetOwnedSession(userId, gameId);
        lock (session.SyncRoot)
        {
            return ToResponse(session);
        }
    }

    public WordBlastShotResponse Shoot(Guid userId, Guid gameId, Guid optionId)
    {
        var session = GetOwnedSession(userId, gameId);
        lock (session.SyncRoot)
        {
            EnsureGameInProgress(session);
            var question = CurrentQuestion(session);
            if (question.Outcome is not null)
            {
                throw new WordBlastQuestionAlreadyResolvedException();
            }

            if (_timeProvider.GetUtcNow() >= session.DeadlineUtc)
            {
                Resolve(session, question, null, "timeout");
                return new WordBlastShotResponse(
                    "timeout",
                    WordleScoring.Normalize(question.Answer.Word),
                    0,
                    ToResponse(session));
            }

            if (!question.Options.Any(option => option.OptionId == optionId))
            {
                throw new WordBlastInvalidOptionException();
            }

            var correctOption = question.Options.Single(option =>
                string.Equals(
                    option.Word,
                    WordleScoring.Normalize(question.Answer.Word),
                    StringComparison.Ordinal));
            var isCorrect = optionId == correctOption.OptionId;
            var outcome = isCorrect ? "correct" : "wrong";
            var pointsEarned = isCorrect ? PointsPerCorrectAnswer : 0;
            Resolve(session, question, optionId, outcome);

            return new WordBlastShotResponse(
                outcome,
                WordleScoring.Normalize(question.Answer.Word),
                pointsEarned,
                ToResponse(session));
        }
    }

    public WordBlastAdvanceResponse Advance(Guid userId, Guid gameId)
    {
        var session = GetOwnedSession(userId, gameId);
        lock (session.SyncRoot)
        {
            if (session.Status == WordBlastGameStatus.Completed)
            {
                return new WordBlastAdvanceResponse(null, null, ToResponse(session));
            }

            var question = CurrentQuestion(session);
            if (question.Outcome is null)
            {
                if (_timeProvider.GetUtcNow() < session.DeadlineUtc)
                {
                    throw new WordBlastQuestionNotExpiredException();
                }

                Resolve(session, question, null, "timeout");
            }

            var previousOutcome = question.Outcome;
            var correctWord = WordleScoring.Normalize(question.Answer.Word);
            if (session.CurrentQuestionIndex == TotalQuestions - 1)
            {
                session.Status = WordBlastGameStatus.Completed;
            }
            else
            {
                session.CurrentQuestionIndex++;
                session.DeadlineUtc = _timeProvider.GetUtcNow().Add(QuestionDuration);
            }

            return new WordBlastAdvanceResponse(
                previousOutcome,
                correctWord,
                ToResponse(session));
        }
    }

    private async Task<IReadOnlyList<WordleWord>> GetUsableWordsAsync(
        CancellationToken cancellationToken)
    {
        var records = await _wordRepository.GetActiveWordsAsync(cancellationToken);
        var words = records
            .Where(word =>
                WordleScoring.IsValidWord(word.Word) &&
                !string.IsNullOrWhiteSpace(word.Meaning))
            .GroupBy(word => WordleScoring.Normalize(word.Word), StringComparer.Ordinal)
            .Select(group => group.First())
            .ToArray();

        return words.Length >= OptionsPerQuestion
            ? words
            : throw new WordBlastWordsUnavailableException();
    }

    private static IReadOnlyList<WordleWord> SelectAnswerWords(IReadOnlyList<WordleWord> words)
    {
        if (words.Count >= TotalQuestions)
        {
            return Shuffle(words).Take(TotalQuestions).ToArray();
        }

        var answers = new List<WordleWord>(TotalQuestions);
        while (answers.Count < TotalQuestions)
        {
            var cycle = Shuffle(words).ToArray();
            if (answers.Count > 0 &&
                cycle.Length > 1 &&
                string.Equals(
                    WordleScoring.Normalize(answers[^1].Word),
                    WordleScoring.Normalize(cycle[0].Word),
                    StringComparison.Ordinal))
            {
                (cycle[0], cycle[1]) = (cycle[1], cycle[0]);
            }

            answers.AddRange(cycle.Take(TotalQuestions - answers.Count));
        }

        return answers;
    }

    private static WordBlastQuestionState CreateQuestion(
        WordleWord answer,
        IReadOnlyList<WordleWord> words)
    {
        var options = new List<WordleWord> { answer };
        options.AddRange(
            Shuffle(words.Where(word =>
                !string.Equals(
                    WordleScoring.Normalize(word.Word),
                    WordleScoring.Normalize(answer.Word),
                    StringComparison.Ordinal)).ToArray())
            .Take(OptionsPerQuestion - 1));

        return new WordBlastQuestionState
        {
            Answer = answer,
            Options = Shuffle(options)
                .Select(word => new WordBlastOption(
                    Guid.NewGuid(),
                    WordleScoring.Normalize(word.Word)))
                .ToArray()
        };
    }

    private static IReadOnlyList<T> Shuffle<T>(IReadOnlyList<T> items)
    {
        var shuffled = items.ToArray();
        for (var index = shuffled.Length - 1; index > 0; index--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
            (shuffled[index], shuffled[swapIndex]) = (shuffled[swapIndex], shuffled[index]);
        }

        return shuffled;
    }

    private WordBlastGameSession GetOwnedSession(Guid userId, Guid gameId)
    {
        var session = _sessionStore.Find(gameId);
        if (session is null || session.UserId != userId)
        {
            throw new WordBlastGameNotFoundException();
        }

        return session;
    }

    private static WordBlastQuestionState CurrentQuestion(WordBlastGameSession session) =>
        session.Questions[session.CurrentQuestionIndex];

    private static void EnsureGameInProgress(WordBlastGameSession session)
    {
        if (session.Status != WordBlastGameStatus.InProgress)
        {
            throw new WordBlastGameFinishedException();
        }
    }

    private static void Resolve(
        WordBlastGameSession session,
        WordBlastQuestionState question,
        Guid? selectedOptionId,
        string outcome)
    {
        question.SelectedOptionId = selectedOptionId;
        question.Outcome = outcome;
        if (outcome == "correct")
        {
            session.Score += PointsPerCorrectAnswer;
            session.CorrectAnswers++;
        }
        else
        {
            session.WrongAnswers++;
        }
    }

    private static WordBlastGameResponse ToResponse(WordBlastGameSession session)
    {
        var isCompleted = session.Status == WordBlastGameStatus.Completed;
        var currentQuestion = isCompleted
            ? null
            : new WordBlastQuestion(
                session.CurrentQuestionIndex + 1,
                TotalQuestions,
                CurrentQuestion(session).Answer.Meaning,
                session.DeadlineUtc,
                CurrentQuestion(session).Options,
                CurrentQuestion(session).Outcome,
                CurrentQuestion(session).SelectedOptionId,
                CurrentQuestion(session).Outcome is null
                    ? null
                    : WordleScoring.Normalize(CurrentQuestion(session).Answer.Word));
        var result = isCompleted
            ? new WordBlastResult(
                TotalQuestions,
                session.Score,
                session.CorrectAnswers,
                session.WrongAnswers,
                session.CorrectAnswers * 100 / TotalQuestions)
            : null;

        return new WordBlastGameResponse(
            session.Id,
            isCompleted ? "completed" : "inProgress",
            session.Score,
            session.CorrectAnswers,
            session.WrongAnswers,
            currentQuestion,
            result);
    }
}
