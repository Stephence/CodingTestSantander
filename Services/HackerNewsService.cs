using System.Collections.Concurrent;
using CodingTestSantander.Models;
using Microsoft.Extensions.Caching.Memory;

namespace CodingTestSantander.Services;

public class HackerNewsService
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly SemaphoreSlim _semaphore = new(8);
    private static readonly TimeSpan BestStoriesCacheDuration = TimeSpan.FromMinutes(1.5);
    private static readonly TimeSpan StoryCacheDuration = TimeSpan.FromMinutes(5);

    public HackerNewsService(IHttpClientFactory httpClientFactory, IMemoryCache cache)
    {
        _httpClient = httpClientFactory.CreateClient("hackernews");
        _cache = cache;
    }

    public async Task<List<StoryDto>> GetBestStoriesAsync(int n, CancellationToken ct = default)
    {
        n = Math.Clamp(n, 1, 500);

        var bestIds = await GetBestStoryIdsAsync(ct);
        if (bestIds.Length == 0)
            return [];

        int fetchCount = Math.Min(bestIds.Length, Math.Max(n * 2, 60));
        var candidateIds = bestIds.Take(fetchCount).ToArray();

        var fetchTasks = candidateIds.Select(id => GetStoryItemAsync(id, ct));
        var items = await Task.WhenAll(fetchTasks);

        var valid = items
            .Where(i => i is { Type: "story", Title: not null, Score: not null })
            .Select(i => i!);

        return valid
            .OrderByDescending(i => i.Score!.Value)
            .Take(n)
            .Select(MapToDto)
            .ToList();
    }

    private async Task<long[]> GetBestStoryIdsAsync(CancellationToken ct)
    {
        const string key = "hn:beststories:ids";
        if (_cache.TryGetValue(key, out long[]? cached) && cached is { Length: > 0 })
            return cached;

        try
        {
            var ids = await _httpClient.GetFromJsonAsync<long[]>("beststories.json", ct) ?? [];
            if (ids.Length > 0)
                _cache.Set(key, ids, BestStoriesCacheDuration);
            return ids;
        }
        catch
        {
            return [];
        }
    }

    private async Task<HackerNewsItem?> GetStoryItemAsync(long id, CancellationToken ct)
    {
        string key = $"hn:item:{id}";
        if (_cache.TryGetValue(key, out HackerNewsItem? cached) && cached is not null)
            return cached;

        await _semaphore.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(key, out cached) && cached is not null)
                return cached;

            var item = await _httpClient.GetFromJsonAsync<HackerNewsItem>($"item/{id}.json", ct);
            if (item is { Type: "story", Title: not null })
            {
                _cache.Set(key, item, StoryCacheDuration);
                return item;
            }
            return null;
        }
        catch
        {
            return null;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static StoryDto MapToDto(HackerNewsItem item)
    {
        var time = DateTimeOffset.FromUnixTimeSeconds(item.Time)
            .ToString("yyyy-MM-ddTHH:mm:ss+00:00");

        return new StoryDto(
            item.Title ?? string.Empty,
            item.Url ?? string.Empty,
            item.By ?? string.Empty,
            time,
            (int)(item.Score ?? 0),
            (int)(item.Descendants ?? 0)
        );
    }
}