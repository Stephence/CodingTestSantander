# Hacker News Best Stories API -  Santander Coding Test

This is my implementation of a RESTful API using ASP.NET Core 8 to retrieve the top N best stories from the Hacker News API, sorted by score in descending order.

## How to Run

### Prerequisites
- .NET 8 SDK

### Steps
1. Clone the repository
2. Restore dependencies:
   ```bash
   dotnet restore
   ```
3. Run the application:
   ```bash
   dotnet run
   ```
   The API will be available at `http://localhost:5000` (or the URL shown in the console).

### Test the endpoint
```bash
curl "http://localhost:5000/best-stories?n=5"
```

Example response:
```json
[
  {
    "title": "A uBlock Origin update was rejected from the Chrome Web Store",
    "uri": "https://github.com/uBlockOrigin/uBlock-issues/issues/745",
    "postedBy": "ismaildonmez",
    "time": "2019-10-12T13:43:01+00:00",
    "score": 1716,
    "commentCount": 572
  }
]
```

## API
- `GET /best-stories?n={n}` — returns the top `n` stories (clamped between 1 and 500)

## Assumptions & Decisions I Made

- I used the `beststories.json` list as a starting point since it's already ranked by Hacker News. However, I still fetch the story details and re-sort them by `score` to strictly follow the requirement of "determined by their score".
- I mapped the `url` field to `uri` and `descendants` to `commentCount`.
- For stories without an external URL, the `uri` field will be empty.
- To prevent overloading the Hacker News API, I implemented strong caching (1.5 minutes for the list of IDs and 5 minutes for individual stories) and limited concurrent requests to a maximum of 8 using `SemaphoreSlim`.
- I used in-memory cache because it is simple and sufficient for this test. In a real production scenario I would use Redis.

## Performance & Efficiency Choices

I focused on making the API efficient and safe under load:
- I only fetch a reasonable number of candidate stories (~2×n, minimum 60)
- Used `Task.WhenAll` with controlled concurrency for parallel fetching
- Everything is fully asynchronous
- No external dependencies — only built-in .NET features

## Enhancements I Would Make With More Time

- Add a Background Service to proactively refresh the cache
- Implement retry policies and circuit breaker (with Polly or built-in resilience)
- Add Swagger/OpenAPI, Health Check endpoint, and Docker support
- Make cache durations configurable via appsettings
- Add unit and integration tests
- Support distributed cache (Redis) for scaling
- Add ETag support for client-side caching
- Implement graceful degradation if the Hacker News API is unavailable

I tried to keep the code as clean, modern, and performant as possible using .NET 8 features (Minimal APIs, records, etc.).

Feel free to ask me anything about the logic or the code — I'm happy to explain!