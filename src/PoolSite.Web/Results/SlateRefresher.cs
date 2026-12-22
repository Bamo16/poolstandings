using System.Collections.Concurrent;
using PoolSite.Core.Slates;
using PoolSite.Data;

namespace PoolSite.Web.Results;

/// <summary>Gives a slate as it stands now, asking ESPN first when that is due (docs/phase-1.md, Results).</summary>
public sealed class SlateRefresher(
    SlateStore store,
    IScoreboardSource source,
    LiveScores live,
    TimeProvider time,
    ILogger<SlateRefresher> logger
)
{
    private static readonly TimeSpan KickoffsLast = TimeSpan.FromHours(6);

    public async Task<CurrentSlate> LoadAsync(string slug, CancellationToken ct)
    {
        var stored = await store.LoadAsync(slug, ct);
        var progress = new SlateProgress(stored.Slate, stored.Results);
        var now = time.GetUtcNow();
        if (!IsDue(stored, progress, now) || !live.TryStartFetch(slug, now))
            return new(progress, live.Get(slug), stored.FetchedAt);

        if (await source.FetchAsync(ct) is not { } scoreboard)
            return new(progress, live.Get(slug), stored.FetchedAt);

        var reading = ScoreboardReader.Read(scoreboard, progress);
        foreach (var warning in reading.Warnings)
            logger.LogWarning("{Slate}: {Warning}", slug, warning);

        await store.SaveFetchAsync(slug, reading.Results, reading.Kickoffs, now, ct);
        live.Set(slug, reading.Live);
        var updated = await store.LoadAsync(slug, ct);

        return new(new(updated.Slate, updated.Results), reading.Live, updated.FetchedAt);
    }

    private static bool IsDue(StoredSlate stored, SlateProgress progress, DateTimeOffset now) =>
        now - (stored.FetchedAt ?? DateTimeOffset.MinValue) > KickoffsLast
        || stored.Slate.Games.Any(game =>
            game.Kickoff <= now && progress.Result(game.Number) is null
        );
}

/// <summary>What this instance last heard of each slate's games in progress, and when it last asked.</summary>
public sealed class LiveScores
{
    private static readonly TimeSpan BetweenFetches = TimeSpan.FromSeconds(30);
    private static readonly Dictionary<int, LiveScore> Nothing = [];

    private readonly ConcurrentDictionary<string, IReadOnlyDictionary<int, LiveScore>> _scores = [];
    private readonly Dictionary<string, DateTimeOffset> _startedAt = [];
    private readonly Lock _lock = new();

    public IReadOnlyDictionary<int, LiveScore> Get(string slug) =>
        _scores.GetValueOrDefault(slug, Nothing);

    public void Set(string slug, IReadOnlyDictionary<int, LiveScore> scores) =>
        _scores[slug] = scores;

    /// <summary>Lets one caller fetch every 30 seconds, whether or not the last fetch worked.</summary>
    public bool TryStartFetch(string slug, DateTimeOffset now)
    {
        lock (_lock)
        {
            if (_startedAt.TryGetValue(slug, out var startedAt) && now - startedAt < BetweenFetches)
                return false;

            _startedAt[slug] = now;

            return true;
        }
    }
}

/// <param name="Live">Games going on now or postponed, by game number.</param>
/// <param name="FetchedAt">When ESPN last answered; null before the first time.</param>
public sealed record CurrentSlate(
    SlateProgress Progress,
    IReadOnlyDictionary<int, LiveScore> Live,
    DateTimeOffset? FetchedAt
);
