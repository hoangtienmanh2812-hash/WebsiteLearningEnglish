using System.Net;
using System.Text;
using EnglishLearning.Application.Features.Wordle;
using EnglishLearning.Infrastructure.Wordle;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace EnglishLearning.UnitTests;

public sealed class DatamuseWordDictionaryServiceTests
{
    [Fact]
    public async Task IsValidWordAsync_UsesExactMatchAndCachesTheResult()
    {
        var handler = new ResponseHandler(_ => JsonResponse("""[{"word":"small","score":100000}]"""));
        using var client = CreateClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(client, cache);

        Assert.True(await service.IsValidWordAsync("small"));
        Assert.True(await service.IsValidWordAsync("SMALL"));
        Assert.Equal(1, handler.RequestCount);
        Assert.Equal("?sp=SMALL&max=1000", handler.LastRequestUri?.Query);
    }

    [Fact]
    public async Task IsValidWordAsync_RejectsSimilarButNotExactResults()
    {
        var handler = new ResponseHandler(_ => JsonResponse("""[{"word":"SMALLER","score":100000}]"""));
        using var client = CreateClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(client, cache);

        Assert.False(await service.IsValidWordAsync("SMALL"));
        Assert.Equal(1, handler.RequestCount);
    }

    [Theory]
    [InlineData("ABC")]
    [InlineData("AB12C")]
    [InlineData("TOO LONG")]
    public async Task IsValidWordAsync_RejectsMalformedWordsWithoutCallingDatamuse(string word)
    {
        var handler = new ResponseHandler(_ => JsonResponse("[]"));
        using var client = CreateClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(client, cache);

        Assert.False(await service.IsValidWordAsync(word));
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task IsValidWordAsync_ThrowsWhenDatamuseReturnsAnError()
    {
        var handler = new ResponseHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = CreateClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(client, cache);

        await Assert.ThrowsAsync<WordDictionaryUnavailableException>(
            () => service.IsValidWordAsync("ABOUT"));
    }

    [Fact]
    public async Task IsValidWordAsync_ThrowsWhenDatamuseCannotBeReached()
    {
        var handler = new ResponseHandler((_, _) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("Connection failed.")));
        using var client = CreateClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(client, cache);

        var exception = await Assert.ThrowsAsync<WordDictionaryUnavailableException>(
            () => service.IsValidWordAsync("ABOUT"));

        Assert.Contains("tạm thời không khả dụng", exception.Message);
    }

    [Fact]
    public async Task IsValidWordAsync_ReportsTimeoutAsDictionaryUnavailable()
    {
        var handler = new ResponseHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return JsonResponse("[]");
        });
        using var client = CreateClient(handler);
        client.Timeout = TimeSpan.FromMilliseconds(50);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(client, cache);

        var exception = await Assert.ThrowsAsync<WordDictionaryUnavailableException>(
            () => service.IsValidWordAsync("ABOUT"));

        Assert.Contains("phản hồi quá chậm", exception.Message);
    }

    [Fact]
    public async Task IsValidWordAsync_CoalescesConcurrentRequestsForTheSameWord()
    {
        var requestStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowResponse = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new ResponseHandler(async (_, _) =>
        {
            requestStarted.TrySetResult();
            await allowResponse.Task;
            return JsonResponse("""[{"word":"EIGHT","score":100000}]""");
        });
        using var client = CreateClient(handler);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(client, cache);

        var firstRequest = service.IsValidWordAsync("EIGHT");
        await requestStarted.Task;
        var secondRequest = service.IsValidWordAsync("eight");
        allowResponse.TrySetResult();

        Assert.True(await firstRequest);
        Assert.True(await secondRequest);
        Assert.Equal(1, handler.RequestCount);
    }

    private static DatamuseWordDictionaryService CreateService(HttpClient client, IMemoryCache cache) =>
        new(
            new FixedHttpClientFactory(client),
            cache,
            NullLogger<DatamuseWordDictionaryService>.Instance);

    private static HttpClient CreateClient(ResponseHandler handler) =>
        new(handler)
        {
            BaseAddress = new Uri("https://api.datamuse.com/"),
            Timeout = TimeSpan.FromSeconds(5)
        };

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class ResponseHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _send;
        private int _requestCount;

        public ResponseHandler(Func<HttpRequestMessage, HttpResponseMessage> send)
            : this((request, _) => Task.FromResult(send(request)))
        {
        }

        public ResponseHandler(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        {
            _send = send;
        }

        public int RequestCount => Volatile.Read(ref _requestCount);
        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            Interlocked.Increment(ref _requestCount);
            return _send(request, cancellationToken);
        }
    }

    private sealed class FixedHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }
}
