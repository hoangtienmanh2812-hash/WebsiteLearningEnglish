using EnglishLearning.Application.Features.Wordle.DTOs;

namespace EnglishLearning.Application.Features.Wordle;

public static class WordleScoring
{
    public static bool IsValidWord(string? word)
    {
        return word is { Length: 5 } &&
            word.All(character => character is >= 'A' and <= 'Z' or >= 'a' and <= 'z');
    }

    public static string Normalize(string word) => word.Trim().ToUpperInvariant();

    public static IReadOnlyList<WordleLetterFeedback> Evaluate(string guess, string answer)
    {
        var feedback = Enumerable.Range(0, 5)
            .Select(index => new WordleLetterFeedback(guess[index], "absent"))
            .ToArray();
        var remainingLetters = new Dictionary<char, int>();

        for (var index = 0; index < 5; index++)
        {
            if (guess[index] == answer[index])
            {
                feedback[index] = new WordleLetterFeedback(guess[index], "correct");
                continue;
            }

            remainingLetters.TryGetValue(answer[index], out var count);
            remainingLetters[answer[index]] = count + 1;
        }

        for (var index = 0; index < 5; index++)
        {
            if (feedback[index].Status == "correct" ||
                !remainingLetters.TryGetValue(guess[index], out var count) ||
                count == 0)
            {
                continue;
            }

            feedback[index] = new WordleLetterFeedback(guess[index], "present");
            remainingLetters[guess[index]] = count - 1;
        }

        return feedback;
    }

    public static string SelectDailyWord(IEnumerable<string> activeWords, DateOnly date)
    {
        var words = activeWords
            .Where(IsValidWord)
            .Select(Normalize)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(word => word, StringComparer.Ordinal)
            .ToArray();

        if (words.Length == 0)
        {
            throw new WordleWordsUnavailableException();
        }

        return words[date.DayNumber % words.Length];
    }
}
