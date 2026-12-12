using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EnglishLearning.Application.Features.Wordle;
using EnglishLearning.Application.Features.Wordle.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace EnglishLearning.Infrastructure.Wordle;

public sealed class DatamuseWordDictionaryService : IWordDictionaryService
{
    public const string HttpClientName = "DatamuseWordDictionary";

    private const string ServiceUnavailableMessage =
        "Dịch vụ từ điển đang tạm thời không khả dụng. Vui lòng thử lại.";
    private const string TimeoutMessage =
        "Dịch vụ từ điển phản hồi quá chậm. Vui lòng thử lại.";
    private static readonly TimeSpan ValidWordCacheDuration = TimeSpan.FromHours(24);
    private static readonly TimeSpan InvalidWordCacheDuration = TimeSpan.FromMinutes(10);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<DatamuseWordDictionaryService> _logger;
    private readonly ConcurrentDictionary<string, Lazy<Task<bool>>> _inFlightRequests = new(StringComparer.Ordinal);

    public DatamuseWordDictionaryService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        ILogger<DatamuseWordDictionaryService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _logger = logger;
    }

    public async Task<bool> IsValidWordAsync(
        string word,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedWord = word.Trim().ToUpperInvariant();
        if (!IsFiveLetterEnglishWord(normalizedWord))
        {
            return false;
        }

        var cacheKey = $"datamuse:word:{normalizedWord}";
        if (_cache.TryGetValue(cacheKey, out bool cachedResult))
        {
            return cachedResult;
        }

        var pendingRequest = _inFlightRequests.GetOrAdd(
            normalizedWord,
            key => new Lazy<Task<bool>>(
                () => FetchAndCacheAsync(key, cacheKey),
                LazyThreadSafetyMode.ExecutionAndPublication));

        return await pendingRequest.Value.WaitAsync(cancellationToken);
    }

    private async Task<bool> FetchAndCacheAsync(string word, string cacheKey)
    {
        try
        {
            using var httpClient = _httpClientFactory.CreateClient(HttpClientName);
            using var response = await httpClient.GetAsync(
                $"words?sp={Uri.EscapeDataString(word)}&max=1000",
                CancellationToken.None);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Datamuse returned HTTP status {StatusCode} while validating a Wordle guess.",
                    (int)response.StatusCode);
                throw new WordDictionaryUnavailableException(ServiceUnavailableMessage);
            }

            var results = await response.Content.ReadFromJsonAsync<DatamuseWordResult[]>(
                cancellationToken: CancellationToken.None);
            if (results is null)
            {
                throw new JsonException("Datamuse returned an empty response body.");
            }

            var isValid = results.Any(result =>
                string.Equals(result.Word, word, StringComparison.OrdinalIgnoreCase));
            _cache.Set(
                cacheKey,
                isValid,
                isValid ? ValidWordCacheDuration : InvalidWordCacheDuration);
            return isValid;
        }
        catch (OperationCanceledException exception)
        {
            _logger.LogWarning(exception, "Datamuse request timed out while validating a Wordle guess.");
            throw new WordDictionaryUnavailableException(TimeoutMessage, exception);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Datamuse could not be reached while validating a Wordle guess.");
            throw new WordDictionaryUnavailableException(ServiceUnavailableMessage, exception);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "Datamuse returned an invalid response while validating a Wordle guess.");
            throw new WordDictionaryUnavailableException(ServiceUnavailableMessage, exception);
        }
        finally
        {
            _inFlightRequests.TryRemove(word, out _);
        }
    }

    private static bool IsFiveLetterEnglishWord(string word)
    {
        return word.Length == 5 && word.All(character => character is >= 'A' and <= 'Z');
    }

    private sealed class DatamuseWordResult
    {
        [JsonPropertyName("word")]
        public string Word { get; init; } = string.Empty;
    }
}
