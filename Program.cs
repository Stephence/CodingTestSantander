using CodingTestSantander.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("hackernews", client =>
{
    client.BaseAddress = new Uri("https://hacker-news.firebaseio.com/v0/");
    client.Timeout = TimeSpan.FromSeconds(12);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("HackerNewsBestStories/1.0");
});
builder.Services.AddSingleton<HackerNewsService>();

var app = builder.Build();

app.MapGet("/best-stories", async (HackerNewsService svc, int n = 10, CancellationToken ct = default) =>
{
    var stories = await svc.GetBestStoriesAsync(n, ct);
    return Results.Ok(stories);
})
.WithName("GetBestStories");

app.Run();